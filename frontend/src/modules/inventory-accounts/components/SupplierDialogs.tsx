// Supplier dialogs (Figma "Select Supplier" and "Add New Supplier"): search by name, code, phone or tax number; add a
// supplier without leaving the document. The form is also used on the Suppliers page.
import { zodResolver } from '@hookform/resolvers/zod'
import { Plus, Search } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import { useCountries } from '@/core/companies/api'
import { useCurrentCompany } from '@/core/dashboard/hooks/useDashboard'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { Button, Checkbox, FormError, Modal, SelectField, Skeleton, Spinner, TextField, useToast } from '@/shared/ui'
import { useSaveSupplier, useSuppliers, type Supplier } from '../api'

export function SupplierPickerModal({ open, onClose, onPick }: { open: boolean; onClose: () => void; onPick: (s: Supplier) => void }) {
  const { t } = useTranslation('inventory')
  const [query, setQuery] = useState('')
  const [debounced, setDebounced] = useState('')
  const [adding, setAdding] = useState(false)

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(query.trim()), 200)
    return () => clearTimeout(timer)
  }, [query])

  const suppliers = useSuppliers(debounced, open)
  const active = suppliers.data?.filter((s) => s.isActive) ?? []
  const pick = (s: Supplier) => {
    onPick(s)
    onClose()
  }

  return (
    <>
      <Modal open={open && !adding} title={t('suppliers.selectTitle')} onClose={onClose}>
        <div className="space-y-3 text-ink">
          <div className="relative">
            <Search size={16} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute start-3 top-1/2 -translate-y-1/2 text-muted" />
            <input
              type="search"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder={t('suppliers.searchPlaceholder')}
              aria-label={t('suppliers.search')}
              className="focus-ring h-10 w-full rounded-lg border border-line ps-9 pe-3 text-[13px]"
              autoFocus
            />
          </div>
          <ul className="max-h-[45vh] space-y-2 overflow-y-auto">
            {suppliers.isPending && [0, 1].map((i) => <Skeleton key={i} className="h-14 rounded-lg" />)}
            {suppliers.isSuccess && active.length === 0 && <li className="rounded-lg bg-gray-50 px-4 py-6 text-center text-xs text-muted">{t('suppliers.noMatches')}</li>}
            {active.map((s) => (
              <li key={s.id}>
                <button type="button" onClick={() => pick(s)} className="focus-ring w-full rounded-lg bg-gray-50 px-4 py-3 text-start hover:bg-brand-50/60">
                  <span className="block text-[13px] font-semibold">{s.name}</span>
                  <span className="mt-0.5 block text-xs text-muted" dir="ltr">
                    {[s.code, s.phone, s.taxNumber && `${t('suppliers.taxShort')} ${s.taxNumber}`].filter(Boolean).join(' · ')}
                  </span>
                </button>
              </li>
            ))}
          </ul>
          <div className="flex justify-between border-t border-line pt-3">
            <Button variant="ghost" onClick={() => setAdding(true)}>
              <Plus size={15} strokeWidth={2} aria-hidden="true" />
              {t('suppliers.addNew')}
            </Button>
            <Button variant="outline" onClick={onClose}>
              {t('actions.cancel', { ns: 'common' })}
            </Button>
          </div>
        </div>
      </Modal>
      <SupplierFormModal supplier={adding ? 'new' : null} initialName={query} onClose={() => setAdding(false)} onSaved={pick} />
    </>
  )
}

const schema = z.object({
  name: z.string().trim().min(1, 'validation.required').max(200, 'validation.tooLong'),
  code: z.string().trim().max(40, 'validation.tooLong'),
  contactPerson: z.string().trim().max(200, 'validation.tooLong'),
  phone: z.string().trim().max(32, 'validation.tooLong'),
  email: z.union([z.literal(''), z.email('validation.email')]),
  address: z.string().trim().max(500, 'validation.tooLong'),
  taxNumber: z.string().trim().toUpperCase().max(32, 'validation.tooLong'),
  paymentTermsDays: z.coerce.number<string>().int().min(0).max(365),
  openingBalance: z.coerce.number<string>(),
  isActive: z.boolean(),
})

type FormIn = z.input<typeof schema>
type FormOut = z.output<typeof schema>

const TERMS = [0, 7, 15, 30, 45, 60, 90]
const FIELDS = ['name', 'code', 'contactPerson', 'phone', 'email', 'address', 'taxNumber', 'paymentTermsDays', 'openingBalance'] as const

export function SupplierFormModal({
  supplier,
  initialName,
  onClose,
  onSaved,
}: {
  supplier: Supplier | 'new' | null
  initialName?: string
  onClose: () => void
  onSaved?: (s: Supplier) => void
}) {
  const { t } = useTranslation('inventory')
  const existing = supplier && supplier !== 'new' ? supplier : null
  return (
    <Modal open={!!supplier} size="lg" title={existing ? t('suppliers.editTitle') : t('suppliers.addTitle')} onClose={onClose}>
      {supplier && <SupplierForm key={existing?.id ?? 'new'} existing={existing} initialName={initialName} onClose={onClose} onSaved={onSaved} />}
    </Modal>
  )
}

function SupplierForm({ existing, initialName, onClose, onSaved }: { existing: Supplier | null; initialName?: string; onClose: () => void; onSaved?: (s: Supplier) => void }) {
  const { t } = useTranslation('inventory')
  const toast = useToast()
  const save = useSaveSupplier()
  const company = useCurrentCompany()
  const countries = useCountries()
  const taxLabel = countries.data?.find((c) => c.code === company.data?.country)?.taxNumberLabel ?? 'TRN'

  const { register, handleSubmit, formState, setError } = useForm<FormIn, unknown, FormOut>({
    resolver: zodResolver(schema),
    defaultValues: {
      name: existing?.name ?? initialName ?? '',
      code: existing?.code ?? '',
      contactPerson: existing?.contactPerson ?? '',
      phone: existing?.phone ?? '',
      email: existing?.email ?? '',
      address: existing?.address ?? '',
      taxNumber: existing?.taxNumber ?? '',
      paymentTermsDays: String(existing?.paymentTermsDays ?? 30),
      openingBalance: String(existing?.openingBalance ?? 0),
      isActive: existing?.isActive ?? true,
    },
  })
  const { errors } = formState

  const submit = handleSubmit((v) =>
    save.mutate(
      {
        id: existing?.id,
        name: v.name,
        code: v.code || undefined,
        contactPerson: v.contactPerson || null,
        phone: v.phone || null,
        email: v.email || null,
        address: v.address || null,
        taxNumber: v.taxNumber || null,
        paymentTermsDays: v.paymentTermsDays,
        openingBalance: v.openingBalance,
        isActive: v.isActive,
      },
      {
        onSuccess: (saved) => {
          toast.success(t(existing ? 'suppliers.updated' : 'suppliers.created', { name: saved.name }))
          onSaved?.(saved)
          onClose()
        },
        onError: (error) => applyServerErrors(error, setError, FIELDS),
      },
    ),
  )

  const hasFieldErrors = Object.values(errors).some((e) => e?.type === 'server')
  const optional = t('optional')

  return (
    <form onSubmit={submit} noValidate className="space-y-4 text-ink">
      <FormError message={save.isError && !hasFieldErrors ? errorMessage(t, save.error) : null} />
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <div className="sm:col-span-2">
          <TextField label={t('suppliers.name')} autoFocus error={fieldError(t, errors.name)} {...register('name')} />
        </div>
        <TextField label={t('suppliers.code')} optional={existing ? undefined : t('suppliers.codeAuto')} dir="ltr" error={fieldError(t, errors.code)} {...register('code')} />
        <TextField label={t('suppliers.phone')} optional={optional} type="tel" dir="ltr" error={fieldError(t, errors.phone)} {...register('phone')} />
        <TextField label={`${t('suppliers.taxNumber')} (${taxLabel})`} optional={optional} dir="ltr" error={fieldError(t, errors.taxNumber)} {...register('taxNumber')} />
        <SelectField label={t('suppliers.paymentTerms')} error={fieldError(t, errors.paymentTermsDays)} {...register('paymentTermsDays')}>
          {TERMS.map((d) => (
            <option key={d} value={d}>
              {d === 0 ? t('suppliers.onReceipt') : t('suppliers.days', { count: d })}
            </option>
          ))}
        </SelectField>
        <TextField label={t('suppliers.contactPerson')} optional={optional} error={fieldError(t, errors.contactPerson)} {...register('contactPerson')} />
        <TextField label={t('suppliers.email')} optional={optional} type="email" dir="ltr" error={fieldError(t, errors.email)} {...register('email')} />
        <div className="sm:col-span-2">
          <TextField label={t('suppliers.address')} optional={optional} error={fieldError(t, errors.address)} {...register('address')} />
        </div>
        <TextField
          label={t('suppliers.openingBalance')}
          type="number"
          step="0.01"
          dir="ltr"
          hint={t('suppliers.openingBalanceHint')}
          error={fieldError(t, errors.openingBalance)}
          {...register('openingBalance')}
        />
        {existing && <Checkbox className="self-end pb-2" label={t('suppliers.active')} {...register('isActive')} />}
      </div>
      <p className="text-xs text-muted">{t('suppliers.companyWide')}</p>
      <div className="flex justify-end gap-3 border-t border-line pt-4">
        <Button variant="outline" onClick={onClose} disabled={save.isPending}>
          {t('actions.cancel', { ns: 'common' })}
        </Button>
        <Button type="submit" disabled={save.isPending}>
          {save.isPending && <Spinner />}
          {t('actions.save', { ns: 'common' })}
        </Button>
      </div>
    </form>
  )
}
