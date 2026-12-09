// Add / edit an item (spec 5.12; Figma "Product Master" form), in tabs: General (names, code, type, category, brand,
// barcodes, image), Pricing & Tax, Units (base unit and alternate units with factors) and Stock levels (reorder level,
// opening stock on a new item, stock per branch). Fields with errors switch to their tab.
import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeft, ImageUp, Package, Plus, Trash2 } from 'lucide-react'
import { useRef, useState, type ChangeEvent } from 'react'
import { useFieldArray, useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { z } from 'zod'
import { useTaxSettings } from '@/core/settings/companySettingsApi'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { Button, Checkbox, ConfirmDialog, FormError, IconButton, PageHeader, SelectField, Skeleton, Spinner, TextField, useToast } from '@/shared/ui'
import { useBrands, useCategories, useDeleteItem, useItem, useItemImage, useSaveItem, useUnits, type Item } from '../api'
import { tdClass, thClass, useFormat } from '../components/format'

const num = (message = 'validation.invalidAmount') =>
  z
    .string()
    .trim()
    .refine((v) => v === '' || (Number.isFinite(Number(v)) && Number(v) >= 0), message)

const schema = z.object({
  name: z.string().trim().min(1, 'validation.required').max(200, 'validation.tooLong'),
  nameAr: z.string().trim().max(200, 'validation.tooLong'),
  code: z.string().trim().max(40, 'validation.tooLong'),
  type: z.enum(['Stock', 'Service', 'NonStock']),
  categoryId: z.string(),
  brandId: z.string(),
  baseUnit: z.string().min(1),
  purchasePrice: num(),
  sellingPrice: num(),
  taxRate: z.string(),
  hsnSac: z
    .string()
    .trim()
    .refine((v) => v === '' || /^\d{2,16}$/.test(v), 'validation.hsn'),
  reorderLevel: num(),
  location: z.string().trim().max(64, 'validation.tooLong'),
  description: z.string().max(2000, 'validation.tooLong'),
  isActive: z.boolean(),
  barcodes: z.array(z.object({ barcode: z.string().trim().max(64, 'validation.tooLong'), unit: z.string() })).max(10),
  units: z
    .array(
      z.object({
        unit: z.string().min(1, 'validation.required'),
        factor: z
          .string()
          .trim()
          .refine((v) => Number(v) > 0, 'validation.factor'),
        sellingPrice: num(),
      }),
    )
    .max(5),
  openingQuantity: num(),
  openingCost: num(),
})

type Values = z.infer<typeof schema>
type Tab = 'general' | 'pricing' | 'units' | 'stock'

const TAB_FIELDS: Record<Tab, (keyof Values)[]> = {
  general: ['name', 'nameAr', 'code', 'type', 'categoryId', 'brandId', 'barcodes', 'location', 'description'],
  pricing: ['purchasePrice', 'sellingPrice', 'taxRate', 'hsnSac'],
  units: ['baseUnit', 'units'],
  stock: ['reorderLevel', 'openingQuantity', 'openingCost'],
}

const SERVER_FIELDS = ['name', 'nameAr', 'code', 'type', 'categoryId', 'brandId', 'baseUnit', 'purchasePrice', 'sellingPrice', 'taxRate', 'hsnSac',
  'reorderLevel', 'location', 'description', 'barcodes', 'units'] as const

const toValues = (i?: Item): Values => ({
  name: i?.name ?? '',
  nameAr: i?.nameAr ?? '',
  code: i?.code ?? '',
  type: i?.type ?? 'Stock',
  categoryId: i?.categoryId ?? '',
  brandId: i?.brandId ?? '',
  baseUnit: i?.baseUnit ?? 'PCS',
  purchasePrice: i ? String(i.purchasePrice) : '',
  sellingPrice: i ? String(i.sellingPrice) : '',
  taxRate: i?.taxRate == null ? '' : String(i.taxRate),
  hsnSac: i?.hsnSac ?? '',
  reorderLevel: i ? String(i.reorderLevel) : '0',
  location: i?.location ?? '',
  description: i?.description ?? '',
  isActive: i?.isActive ?? true,
  barcodes: (i?.barcodes ?? []).map((b) => ({ barcode: b.barcode, unit: b.unit ?? '' })),
  units: (i?.units ?? []).map((u) => ({ unit: u.unit, factor: String(u.factor), sellingPrice: u.sellingPrice == null ? '' : String(u.sellingPrice) })),
  openingQuantity: '',
  openingCost: '',
})

export default function ItemFormPage() {
  const { id } = useParams()
  const item = useItem(id)
  const { t } = useTranslation('inventory')
  if (id && item.isPending) return <Skeleton className="h-96 w-full rounded-xl" />
  if (id && item.isError) return <FormError message={errorMessage(t, item.error)} />
  return <ItemForm key={item.data?.id ?? 'new'} item={item.data} />
}

function ItemForm({ item }: { item?: Item }) {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const toast = useToast()
  const f = useFormat()
  const save = useSaveItem()
  const remove = useDeleteItem()
  const image = useItemImage()
  const units = useUnits()
  const categories = useCategories()
  const brands = useBrands()
  const tax = useTaxSettings()
  const [tab, setTab] = useState<Tab>('general')
  const [pendingImage, setPendingImage] = useState<File | null>(null)
  const [deleting, setDeleting] = useState(false)
  const fileInput = useRef<HTMLInputElement>(null)

  const { register, handleSubmit, formState, setError, control } = useForm<Values>({ resolver: zodResolver(schema), defaultValues: toValues(item) })
  const { errors } = formState
  const barcodes = useFieldArray({ control, name: 'barcodes' })
  const altUnits = useFieldArray({ control, name: 'units' })
  const [type, baseUnit, unitRows] = useWatch({ control, name: ['type', 'baseUnit', 'units'] })

  /** Show the first tab that has an error. */
  const jumpToErrors = (errs: FieldErrors<Values>) => {
    const first = (Object.keys(TAB_FIELDS) as Tab[]).find((k) => TAB_FIELDS[k].some((field) => errs[field]))
    if (first) setTab(first)
  }

  const submit = handleSubmit(
    (v) =>
      save.mutate(
        {
          id: item?.id,
          code: v.code || undefined,
          name: v.name,
          nameAr: v.nameAr || undefined,
          type: v.type,
          categoryId: v.categoryId || null,
          brandId: v.brandId || null,
          baseUnit: v.baseUnit,
          purchasePrice: Number(v.purchasePrice || 0),
          sellingPrice: Number(v.sellingPrice || 0),
          taxRate: v.taxRate === '' ? null : Number(v.taxRate),
          hsnSac: v.hsnSac || undefined,
          reorderLevel: Number(v.reorderLevel || 0),
          location: v.location || undefined,
          description: v.description || undefined,
          isActive: v.isActive,
          barcodes: v.barcodes.filter((b) => b.barcode).map((b) => ({ barcode: b.barcode, unit: b.unit || null })),
          units: v.units.map((u) => ({ unit: u.unit, factor: Number(u.factor), sellingPrice: u.sellingPrice === '' ? null : Number(u.sellingPrice) })),
          openingStock: !item && Number(v.openingQuantity) > 0 ? { quantity: Number(v.openingQuantity), unitCost: Number(v.openingCost || 0) } : null,
        },
        {
          onSuccess: async (saved) => {
            if (pendingImage) await image.mutateAsync({ id: saved.id, file: pendingImage }).catch((e) => toast.error(errorMessage(t, e)))
            toast.success(t(item ? 'itemForm.updated' : 'itemForm.created', { name: saved.name }))
            navigate('/inventory/items')
          },
          onError: (error) => {
            applyServerErrors(error, setError, SERVER_FIELDS)
            setTimeout(() => jumpToErrors(formState.errors), 0)
          },
        },
      ),
    jumpToErrors,
  )

  const onImage = (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0]
    e.target.value = ''
    if (!file) return
    if (!['image/png', 'image/jpeg', 'image/webp'].includes(file.type)) return toast.error(t('itemForm.imageFormat'))
    if (file.size > 2 * 1024 * 1024) return toast.error(t('itemForm.imageTooLarge'))
    if (item) image.mutate({ id: item.id, file }, { onError: (err) => toast.error(errorMessage(t, err)) })
    else setPendingImage(file)
  }

  const imageUrl = pendingImage ? URL.createObjectURL(pendingImage) : item?.imageUrl
  const hasFieldErrors = Object.values(errors).some((e) => e?.type === 'server')
  const optional = t('optional')
  const tabs: { key: Tab; hidden?: boolean }[] = [{ key: 'general' }, { key: 'pricing' }, { key: 'units' }, { key: 'stock', hidden: type !== 'Stock' }]

  return (
    <section>
      <Link to="/inventory/items" className="focus-ring mb-3 inline-flex items-center gap-1.5 rounded text-[13px] text-muted hover:text-ink">
        <ArrowLeft size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
        {t('itemForm.back')}
      </Link>
      <PageHeader
        title={item ? item.name : t('itemForm.newTitle')}
        description={item ? t('itemForm.editDescription', { code: item.code }) : t('itemForm.newDescription')}
        actions={
          item && (
            <Button variant="ghost" onClick={() => setDeleting(true)} className="hover:text-red-600">
              <Trash2 size={15} strokeWidth={1.75} aria-hidden="true" />
              {t('itemForm.delete')}
            </Button>
          )
        }
      />

      <form onSubmit={submit} noValidate className="rounded-xl border border-line bg-white">
        <div role="tablist" aria-label={t('itemForm.sections')} className="flex gap-1 overflow-x-auto border-b border-line px-3 pt-2">
          {tabs
            .filter((x) => !x.hidden)
            .map(({ key }) => {
              const hasError = TAB_FIELDS[key].some((field) => errors[field])
              return (
                <button
                  key={key}
                  type="button"
                  role="tab"
                  aria-selected={tab === key}
                  onClick={() => setTab(key)}
                  className={`focus-ring -mb-px flex h-10 items-center gap-1.5 border-b-2 px-3 text-[13px] font-medium whitespace-nowrap ${
                    tab === key ? 'border-brand-600 text-brand-700' : 'border-transparent text-muted hover:text-ink'
                  }`}
                >
                  {t(`itemForm.tabs.${key}`)}
                  {hasError && <span aria-label={t('itemForm.tabHasErrors')} className="size-1.5 rounded-full bg-red-500" />}
                </button>
              )
            })}
        </div>

        <div className="space-y-5 p-5">
          <FormError message={save.isError && !hasFieldErrors ? errorMessage(t, save.error) : null} />

          <div hidden={tab !== 'general'} className="grid grid-cols-1 gap-4 lg:grid-cols-[180px_1fr]">
            <div>
              <p className="text-[13px] font-medium text-ink">{t('itemForm.image')}</p>
              <button
                type="button"
                onClick={() => fileInput.current?.click()}
                className="focus-ring mt-1.5 flex aspect-square w-full max-w-[180px] flex-col items-center justify-center gap-1 overflow-hidden rounded-xl border border-dashed border-gray-300 bg-gray-50 text-xs text-muted hover:border-brand-400"
              >
                {imageUrl ? (
                  <img src={imageUrl} alt="" className="h-full w-full object-cover" />
                ) : (
                  <>
                    <ImageUp size={22} strokeWidth={1.5} aria-hidden="true" />
                    {t('itemForm.uploadImage')}
                    <span className="text-[11px]">{t('itemForm.imageHint')}</span>
                  </>
                )}
              </button>
              <input ref={fileInput} type="file" accept="image/png,image/jpeg,image/webp" className="sr-only" tabIndex={-1} aria-hidden="true" onChange={onImage} />
              {(item?.imageUrl || pendingImage) && (
                <button
                  type="button"
                  className="focus-ring mt-1 rounded text-xs text-muted hover:text-red-600"
                  onClick={() => (pendingImage ? setPendingImage(null) : item && image.mutate({ id: item.id, file: null }))}
                >
                  {t('itemForm.removeImage')}
                </button>
              )}
            </div>
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <TextField label={t('itemForm.name')} autoFocus={!item} error={fieldError(t, errors.name)} {...register('name')} />
              <TextField label={t('itemForm.nameAr')} optional={optional} dir="rtl" error={fieldError(t, errors.nameAr)} {...register('nameAr')} />
              <TextField
                label={t('itemForm.code')}
                optional={item ? undefined : t('itemForm.codeAuto')}
                dir="ltr"
                error={fieldError(t, errors.code)}
                {...register('code')}
              />
              <SelectField label={t('itemForm.type')} hint={t(`itemForm.typeHints.${type}`)} error={fieldError(t, errors.type)} {...register('type')}>
                {(['Stock', 'Service', 'NonStock'] as const).map((x) => (
                  <option key={x} value={x}>
                    {t(`itemTypes.${x}`)}
                  </option>
                ))}
              </SelectField>
              <SelectField label={t('itemForm.category')} optional={optional} error={fieldError(t, errors.categoryId)} {...register('categoryId')}>
                <option value="">{t('itemForm.none')}</option>
                {categories.data?.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                  </option>
                ))}
              </SelectField>
              <SelectField label={t('itemForm.brand')} optional={optional} error={fieldError(t, errors.brandId)} {...register('brandId')}>
                <option value="">{t('itemForm.none')}</option>
                {brands.data?.map((b) => (
                  <option key={b.id} value={b.id}>
                    {b.name}
                  </option>
                ))}
              </SelectField>
              <TextField label={t('itemForm.location')} optional={optional} placeholder={t('itemForm.locationPlaceholder')} error={fieldError(t, errors.location)} {...register('location')} />
              <Checkbox className="self-end pb-2" label={t('itemForm.active')} description={t('itemForm.activeHint')} {...register('isActive')} />

              <fieldset className="sm:col-span-2">
                <div className="mb-2 flex items-center justify-between">
                  <legend className="text-[13px] font-medium text-ink">{t('itemForm.barcodes')}</legend>
                  <Button size="sm" variant="ghost" disabled={barcodes.fields.length >= 10} onClick={() => barcodes.append({ barcode: '', unit: '' })}>
                    <Plus size={14} strokeWidth={2} aria-hidden="true" />
                    {t('itemForm.addBarcode')}
                  </Button>
                </div>
                {barcodes.fields.length === 0 && <p className="rounded-lg bg-gray-50 px-3 py-2 text-xs text-muted">{t('itemForm.noBarcodes')}</p>}
                <div className="space-y-2">
                  {barcodes.fields.map((field, index) => (
                    <div key={field.id} className="flex items-start gap-2">
                      <div className="flex-1">
                        <input
                          aria-label={t('itemForm.barcode')}
                          dir="ltr"
                          className="focus-ring h-9 w-full rounded-lg border border-line px-3 text-[13px]"
                          {...register(`barcodes.${index}.barcode`)}
                          onKeyDown={(e) => e.key === 'Enter' && e.preventDefault()}
                        />
                      </div>
                      <select aria-label={t('itemForm.barcodeUnit')} className="focus-ring h-9 rounded-lg border border-line px-2 text-[13px]" {...register(`barcodes.${index}.unit`)}>
                        <option value="">{baseUnit}</option>
                        {unitRows.filter((u) => u.unit && u.unit !== baseUnit).map((u) => (
                          <option key={u.unit} value={u.unit}>
                            {u.unit}
                          </option>
                        ))}
                      </select>
                      <IconButton label={t('itemForm.removeBarcode')} onClick={() => barcodes.remove(index)} className="hover:text-red-600">
                        <Trash2 size={15} strokeWidth={1.75} />
                      </IconButton>
                    </div>
                  ))}
                </div>
                {errors.barcodes && <p className="mt-1 text-xs text-red-600">{fieldError(t, errors.barcodes) ?? fieldError(t, errors.barcodes.root)}</p>}
              </fieldset>

              <div className="sm:col-span-2">
                <label htmlFor="item-description" className="text-[13px] font-medium text-ink">
                  {t('itemForm.description')} <span className="text-[11px] font-normal text-muted">{optional}</span>
                </label>
                <textarea id="item-description" rows={3} className="focus-ring mt-1.5 w-full rounded-lg border border-line px-3 py-2 text-[13px]" {...register('description')} />
              </div>
            </div>
          </div>

          <div hidden={tab !== 'pricing'} className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <TextField
              label={t('itemForm.sellingPrice')}
              type="number"
              inputMode="decimal"
              step="0.01"
              min="0"
              dir="ltr"
              hint={tax.data?.taxMode !== 'None' ? (tax.data?.pricesIncludeTax ? t('itemForm.priceIncl') : t('itemForm.priceExcl')) : undefined}
              error={fieldError(t, errors.sellingPrice)}
              {...register('sellingPrice')}
            />
            <TextField
              label={t('itemForm.purchasePrice')}
              type="number"
              inputMode="decimal"
              step="0.0001"
              min="0"
              dir="ltr"
              hint={t('itemForm.purchasePriceHint')}
              error={fieldError(t, errors.purchasePrice)}
              {...register('purchasePrice')}
            />
            {tax.data?.taxMode !== 'None' && (
              <SelectField label={t('itemForm.taxRate')} hint={t('itemForm.taxRateHint', { rate: tax.data?.defaultTaxRate ?? '' })} error={fieldError(t, errors.taxRate)} {...register('taxRate')}>
                <option value="">{t('itemForm.defaultRate', { rate: tax.data?.defaultTaxRate ?? '' })}</option>
                {tax.data?.allowedRates.map((r) => (
                  <option key={r} value={r}>
                    {r} %
                  </option>
                ))}
              </SelectField>
            )}
            {tax.data?.registeredTaxMode === 'IndiaGST' && (
              <TextField label={t('itemForm.hsnSac')} optional={optional} dir="ltr" inputMode="numeric" error={fieldError(t, errors.hsnSac)} {...register('hsnSac')} />
            )}
          </div>

          <div hidden={tab !== 'units'} className="space-y-4">
            <div className="max-w-xs">
              <SelectField label={t('itemForm.baseUnit')} hint={t('itemForm.baseUnitHint')} error={fieldError(t, errors.baseUnit)} {...register('baseUnit')}>
                {(units.data ?? ['PCS']).map((u) => (
                  <option key={u} value={u}>
                    {t(`units.${u}`, { defaultValue: u })} ({u})
                  </option>
                ))}
              </SelectField>
            </div>
            <fieldset>
              <div className="mb-2 flex items-center justify-between">
                <legend className="text-[13px] font-medium text-ink">{t('itemForm.altUnits')}</legend>
                <Button size="sm" variant="ghost" disabled={altUnits.fields.length >= 5} onClick={() => altUnits.append({ unit: '', factor: '', sellingPrice: '' })}>
                  <Plus size={14} strokeWidth={2} aria-hidden="true" />
                  {t('itemForm.addUnit')}
                </Button>
              </div>
              <p className="mb-2 text-xs text-muted">{t('itemForm.altUnitsHint', { base: baseUnit })}</p>
              <div className="space-y-2">
                {altUnits.fields.map((field, index) => (
                  <div key={field.id} className="grid grid-cols-[1fr_1fr_1fr_auto] items-start gap-2">
                    <select aria-label={t('itemForm.unit')} className="focus-ring h-9 rounded-lg border border-line px-2 text-[13px]" {...register(`units.${index}.unit`)}>
                      <option value="">—</option>
                      {(units.data ?? []).filter((u) => u !== baseUnit).map((u) => (
                        <option key={u} value={u}>
                          {u}
                        </option>
                      ))}
                    </select>
                    <div>
                      <input
                        aria-label={t('itemForm.factor', { base: baseUnit })}
                        placeholder={t('itemForm.factorPlaceholder', { base: baseUnit })}
                        type="number"
                        min="0"
                        step="any"
                        dir="ltr"
                        className="focus-ring h-9 w-full rounded-lg border border-line px-3 text-[13px]"
                        {...register(`units.${index}.factor`)}
                      />
                      {errors.units?.[index]?.factor && <p className="mt-1 text-xs text-red-600">{fieldError(t, errors.units[index]?.factor)}</p>}
                    </div>
                    <input
                      aria-label={t('itemForm.unitPrice')}
                      placeholder={t('itemForm.unitPricePlaceholder')}
                      type="number"
                      min="0"
                      step="0.01"
                      dir="ltr"
                      className="focus-ring h-9 w-full rounded-lg border border-line px-3 text-[13px]"
                      {...register(`units.${index}.sellingPrice`)}
                    />
                    <IconButton label={t('itemForm.removeUnit')} onClick={() => altUnits.remove(index)} className="hover:text-red-600">
                      <Trash2 size={15} strokeWidth={1.75} />
                    </IconButton>
                  </div>
                ))}
              </div>
              {errors.units && !Array.isArray(errors.units) && <p className="mt-1 text-xs text-red-600">{fieldError(t, errors.units as { message?: string; type?: string })}</p>}
            </fieldset>
          </div>

          <div hidden={tab !== 'stock'} className="space-y-5">
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
              <TextField
                label={t('itemForm.reorderLevel')}
                type="number"
                min="0"
                step="any"
                dir="ltr"
                hint={t('itemForm.reorderLevelHint', { unit: baseUnit })}
                error={fieldError(t, errors.reorderLevel)}
                {...register('reorderLevel')}
              />
              {!item && (
                <>
                  <TextField
                    label={t('itemForm.openingQuantity')}
                    optional={optional}
                    type="number"
                    min="0"
                    step="any"
                    dir="ltr"
                    hint={t('itemForm.openingHint')}
                    error={fieldError(t, errors.openingQuantity)}
                    {...register('openingQuantity')}
                  />
                  <TextField label={t('itemForm.openingCost')} type="number" min="0" step="0.0001" dir="ltr" error={fieldError(t, errors.openingCost)} {...register('openingCost')} />
                </>
              )}
            </div>
            {item && (
              <div className="relative overflow-x-auto rounded-lg border border-line">
                <table className="w-full text-[13px]">
                  <thead className="bg-gray-50/60">
                    <tr>
                      <th scope="col" className={thClass}>{t('itemForm.branch')}</th>
                      <th scope="col" className={`${thClass} text-end`}>{t('itemForm.quantity')}</th>
                      <th scope="col" className={`${thClass} text-end`}>{t('itemForm.averageCost')}</th>
                      <th scope="col" className={`${thClass} text-end`}>{t('itemForm.value')}</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-line">
                    {item.stock.length === 0 && (
                      <tr>
                        <td colSpan={4} className="px-3 py-4 text-center text-xs text-muted">
                          <Package size={16} strokeWidth={1.5} aria-hidden="true" className="mx-auto mb-1" />
                          {t('itemForm.noStock')}
                        </td>
                      </tr>
                    )}
                    {item.stock.map((s) => (
                      <tr key={s.branchId}>
                        <td className={tdClass}>{s.branchName}</td>
                        <td className={`${tdClass} text-end tabular-nums ${s.quantity < 0 ? 'text-red-600' : ''}`} dir="ltr">{f.qty(s.quantity)} {item.baseUnit}</td>
                        <td className={`${tdClass} text-end tabular-nums`} dir="ltr">{f.cost(s.averageCost)}</td>
                        <td className={`${tdClass} text-end tabular-nums`} dir="ltr">{f.money(s.value)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

        </div>

        <div className="flex justify-end gap-3 border-t border-line px-5 py-3">
          <Button variant="outline" onClick={() => navigate('/inventory/items')} disabled={save.isPending}>
            {t('actions.cancel', { ns: 'common' })}
          </Button>
          <Button type="submit" disabled={save.isPending}>
            {save.isPending && <Spinner />}
            {t('actions.save', { ns: 'common' })}
          </Button>
        </div>
      </form>

      <ConfirmDialog
        open={deleting}
        danger
        title={t('itemForm.deleteTitle')}
        body={t('itemForm.deleteBody', { name: item?.name })}
        confirmLabel={t('itemForm.delete')}
        busy={remove.isPending}
        onClose={() => setDeleting(false)}
        onConfirm={() =>
          item &&
          remove.mutate(item.id, {
            onSuccess: () => {
              toast.success(t('itemForm.deleted', { name: item.name }))
              navigate('/inventory/items')
            },
            onError: (error) => {
              setDeleting(false)
              toast.error(errorMessage(t, error))
            },
          })
        }
      />
    </section>
  )
}
