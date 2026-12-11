// Add / edit dialog of the Master screens (branch, supplier, category, stock location), in the list page's style.
// Server field errors appear under their fields; anything else above the buttons.
import { Trash2 } from 'lucide-react'
import { useState, type FormEvent, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { isApiError } from '@/shared/api/client'
import { Button, Modal } from '@/shared/ui'
import {
  STOCK_LOCATION_TYPES,
  useBranchOptions,
  useCategoryOptions,
  useDeleteMaster,
  useSaveMaster,
  type MasterKey,
  type MasterRow,
} from './api'

type Editable = Exclude<MasterKey, 'company'>
type Values = Record<string, string | boolean>

const inputClass = (invalid: boolean) =>
  `h-8 w-full rounded-lg border bg-white px-3 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100 ${invalid ? 'border-red-400' : 'border-slate-300'}`

/** Form values for a new record, or from the row being edited. */
function initialValues(master: Editable, row: MasterRow | null): Values {
  switch (master) {
    case 'branch': {
      const b = row?.kind === 'branch' ? row.row : null
      return { name: b?.name ?? '', code: b?.code ?? '', address: b?.address ?? '', phone: b?.phone ?? '', active: (b?.status ?? 'Active') === 'Active' }
    }
    case 'supplier': {
      const s = row?.kind === 'supplier' ? row.row : null
      return {
        name: s?.name ?? '', code: s?.code ?? '', contactPerson: s?.contactPerson ?? '', phone: s?.phone ?? '', email: s?.email ?? '',
        address: s?.address ?? '', taxNumber: s?.taxNumber ?? '', paymentTermsDays: String(s?.paymentTermsDays ?? 0),
        openingBalance: String(s?.openingBalance ?? 0), active: s?.isActive ?? true,
      }
    }
    case 'category': {
      const c = row?.kind === 'category' ? row.row : null
      return { name: c?.name ?? '', nameAr: c?.nameAr ?? '', parentId: c?.parentId ?? '', active: c?.isActive ?? true }
    }
    case 'stock-location': {
      const l = row?.kind === 'stock-location' ? row.row : null
      return { name: l?.name ?? '', code: l?.code ?? '', branchId: l?.branchId ?? '', type: l?.type ?? 'Store', active: l?.isActive ?? true }
    }
  }
}

/** The request body each endpoint expects. */
function toBody(master: Editable, v: Values): Record<string, unknown> {
  const text = (k: string) => (String(v[k] ?? '').trim() || undefined)
  switch (master) {
    case 'branch':
      return { name: text('name') ?? '', code: text('code'), address: text('address'), phone: text('phone'), status: v.active ? 'Active' : 'Inactive' }
    case 'supplier':
      return {
        name: text('name') ?? '', code: text('code'), contactPerson: text('contactPerson'), phone: text('phone'), email: text('email'),
        address: text('address'), taxNumber: text('taxNumber'), paymentTermsDays: Number(v.paymentTermsDays || 0),
        openingBalance: Number(v.openingBalance || 0), isActive: v.active,
      }
    case 'category':
      return { name: text('name') ?? '', nameAr: text('nameAr'), parentId: text('parentId') ?? null, isActive: v.active }
    case 'stock-location':
      return { name: text('name') ?? '', code: text('code'), branchId: text('branchId'), type: v.type, isActive: v.active }
  }
}

export function MasterDialog({ master, row, onClose }: { master: Editable; row: MasterRow | null; onClose: () => void }) {
  const { t } = useTranslation('masters')
  const [values, setValues] = useState<Values>(() => initialValues(master, row))
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({})
  const [error, setError] = useState<string | null>(null)
  const save = useSaveMaster(master)
  const remove = useDeleteMaster(master)
  const branches = useBranchOptions(master === 'stock-location')
  const categories = useCategoryOptions(master === 'category')
  const id = row ? row.row.id : undefined
  const set = (key: string, value: string | boolean) => setValues((current) => ({ ...current, [key]: value }))

  const fail = (e: unknown) => {
    if (isApiError(e) && e.problem.errors) {
      setFieldErrors(Object.fromEntries(Object.entries(e.problem.errors).map(([k, m]) => [k, m[0]])))
      setError(null)
    } else setError(isApiError(e) ? (e.problem.title ?? t('error')) : t('error'))
  }

  const submit = (event: FormEvent) => {
    event.preventDefault()
    setFieldErrors({})
    setError(null)
    save.mutate({ id, body: toBody(master, values) }, { onSuccess: onClose, onError: fail })
  }

  const text = (key: string, opts: { required?: boolean; type?: string; dir?: 'ltr' | 'rtl' | 'auto'; wide?: boolean; placeholder?: string } = {}) => (
    <Field label={`${t(`fields.${key}`)}${opts.required ? ' *' : ''}`} error={fieldErrors[key]} wide={opts.wide}>
      <input
        type={opts.type ?? 'text'}
        required={opts.required}
        dir={opts.dir}
        value={String(values[key] ?? '')}
        placeholder={opts.placeholder}
        onChange={(e) => set(key, e.target.value)}
        className={inputClass(!!fieldErrors[key])}
      />
    </Field>
  )

  const selfAndBelow = new Set<string>()
  if (master === 'category' && id && categories.data) {
    // A category cannot move under itself or its own sub-categories.
    selfAndBelow.add(id)
    let grew = true
    while (grew) {
      grew = false
      for (const c of categories.data) if (c.parentId && selfAndBelow.has(c.parentId) && !selfAndBelow.has(c.id)) { selfAndBelow.add(c.id); grew = true }
    }
  }

  const busy = save.isPending || remove.isPending
  return (
    <Modal
      open
      size="lg"
      title={t(row ? 'dialog.editTitle' : 'dialog.addTitle', { name: t(`types.${master}.name`) })}
      onClose={onClose}
      footer={
        <div className="flex w-full flex-wrap items-center justify-between gap-2">
          <span>
            {row && (
              <Button variant="ghost" size="sm" disabled={busy} onClick={() => remove.mutate(row.row.id, { onSuccess: onClose, onError: fail })} className="text-red-600 hover:bg-red-50">
                <Trash2 size={14} /> {t('dialog.delete')}
              </Button>
            )}
          </span>
          <span className="flex gap-2">
            <Button variant="outline" size="sm" onClick={onClose} disabled={busy}>{t('dialog.cancel')}</Button>
            <Button size="sm" type="submit" form="master-form" disabled={busy}>{save.isPending ? t('dialog.saving') : t('dialog.save')}</Button>
          </span>
        </div>
      }
    >
      <form id="master-form" onSubmit={submit} className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        {master === 'branch' && <>
          {text('name', { required: true })}
          {text('code', { dir: 'ltr', placeholder: t('placeholders.autoCode') })}
          {text('address', { wide: true })}
          {text('phone', { type: 'tel', dir: 'ltr' })}
        </>}
        {master === 'supplier' && <>
          {text('name', { required: true })}
          {text('code', { dir: 'ltr', placeholder: t('placeholders.autoCode') })}
          {text('contactPerson')}
          {text('phone', { type: 'tel', dir: 'ltr' })}
          {text('email', { type: 'email', dir: 'ltr' })}
          {text('taxNumber', { dir: 'ltr' })}
          {text('address', { wide: true })}
          {text('paymentTermsDays', { type: 'number', dir: 'ltr' })}
          {text('openingBalance', { type: 'number', dir: 'ltr' })}
        </>}
        {master === 'category' && <>
          {text('name', { required: true })}
          {text('nameAr', { dir: 'rtl' })}
          <Field label={t('fields.parentId')} error={fieldErrors.parentId} wide>
            <select value={String(values.parentId)} onChange={(e) => set('parentId', e.target.value)} className={inputClass(!!fieldErrors.parentId)}>
              <option value="">{t('placeholders.noParent')}</option>
              {categories.data?.filter((c) => !selfAndBelow.has(c.id)).map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
          </Field>
        </>}
        {master === 'stock-location' && <>
          {text('name', { required: true })}
          {text('code', { dir: 'ltr', placeholder: t('placeholders.autoCode') })}
          <Field label={`${t('fields.branchId')} *`} error={fieldErrors.branchId}>
            <select required value={String(values.branchId)} onChange={(e) => set('branchId', e.target.value)} className={inputClass(!!fieldErrors.branchId)}>
              <option value="">{t('placeholders.chooseBranch')}</option>
              {branches.data?.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
            </select>
          </Field>
          <Field label={t('fields.type')} error={fieldErrors.type}>
            <select value={String(values.type)} onChange={(e) => set('type', e.target.value)} className={inputClass(!!fieldErrors.type)}>
              {STOCK_LOCATION_TYPES.map((type) => <option key={type} value={type}>{t(`locationTypes.${type}`)}</option>)}
            </select>
          </Field>
        </>}
        <label className="flex items-center gap-2 text-xs font-medium text-slate-700 sm:col-span-2">
          <input type="checkbox" checked={!!values.active} onChange={(e) => set('active', e.target.checked)} className="size-4 accent-brand-600" />
          {t('fields.active')}
        </label>
        {error && <p role="alert" className="rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-700 sm:col-span-2">{error}</p>}
      </form>
    </Modal>
  )
}

function Field({ label, error, wide, children }: { label: string; error?: string; wide?: boolean; children: ReactNode }) {
  return (
    <label className={`block text-xs font-medium text-slate-700 ${wide ? 'sm:col-span-2' : ''}`}>
      {label}
      <span className="mt-1 block">{children}</span>
      {error && <span className="mt-1 block text-[11px] text-red-600">{error}</span>}
    </label>
  )
}
