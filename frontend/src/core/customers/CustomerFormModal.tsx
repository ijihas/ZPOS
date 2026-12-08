// Add / edit a customer (spec 5.4): name and phone (the search key, unique per company), alternate phone, email,
// tax number (GSTIN in India, TRN in the GCC; in India the GST state follows the GSTIN), preferred language, tags,
// notes and up to five addresses with one default.
import { zodResolver } from '@hookform/resolvers/zod'
import { Plus, Trash2, X } from 'lucide-react'
import { useState, type KeyboardEvent } from 'react'
import { useFieldArray, useForm, useWatch } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import { useCountries } from '@/core/companies/api'
import { useCurrentCompany } from '@/core/dashboard/hooks/useDashboard'
import { useIndiaStates } from '@/core/settings/companySettingsApi'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { Button, FormError, IconButton, Modal, SelectField, Spinner, TextField, useToast } from '@/shared/ui'
import { useSaveCustomer, type Customer } from './api'

const MAX_ADDRESSES = 5
const MAX_TAGS = 10
const GSTIN = /^\d{2}[A-Z]{5}\d{4}[A-Z][1-9A-Z]Z[0-9A-Z]$/
const PHONE = /^\+?[\d\s\-.()]{6,24}$/

const address = z.object({
  id: z.string().nullable().optional(),
  label: z.string().trim().max(50, 'validation.tooLong'),
  line: z.string().trim().min(1, 'validation.required').max(500, 'validation.tooLong'),
  city: z.string().trim().max(100, 'validation.tooLong'),
  postalCode: z.string().trim().max(16, 'validation.tooLong'),
})

const schema = z.object({
  name: z.string().trim().min(1, 'validation.required').max(200, 'validation.tooLong'),
  phone: z.string().trim().min(1, 'validation.required').regex(PHONE, 'validation.customerPhone'),
  alternatePhone: z.union([z.literal(''), z.string().trim().regex(PHONE, 'validation.customerPhone')]),
  email: z.union([z.literal(''), z.email('validation.email')]),
  taxNumber: z.string().trim().toUpperCase().max(32, 'validation.tooLong'),
  stateCode: z.string(),
  preferredLanguage: z.string(),
  notes: z.string().max(2000, 'validation.tooLong'),
  tags: z.array(z.string()).max(MAX_TAGS),
  addresses: z.array(address).max(MAX_ADDRESSES),
  defaultAddress: z.number(),
})

type Values = z.infer<typeof schema>

const FIELDS = ['name', 'phone', 'alternatePhone', 'email', 'taxNumber', 'stateCode', 'preferredLanguage', 'notes', 'tags', 'addresses'] as const

const toValues = (c: Customer | null): Values => ({
  name: c?.name ?? '',
  phone: c?.phone ?? '',
  alternatePhone: c?.alternatePhone ?? '',
  email: c?.email ?? '',
  taxNumber: c?.taxNumber ?? '',
  stateCode: c?.stateCode ?? '',
  preferredLanguage: c?.preferredLanguage ?? '',
  notes: c?.notes ?? '',
  tags: c?.tags ?? [],
  addresses: (c?.addresses ?? []).map((a) => ({ id: a.id ?? null, label: a.label ?? '', line: a.line, city: a.city ?? '', postalCode: a.postalCode ?? '' })),
  defaultAddress: Math.max(0, (c?.addresses ?? []).findIndex((a) => a.isDefault)),
})

type Props = {
  /** The customer to edit, "new" to add one (optionally with a phone typed elsewhere), or null when closed. */
  customer: Customer | 'new' | null
  initialPhone?: string
  onClose: () => void
  onSaved?: (customer: Customer) => void
}

export function CustomerFormModal({ customer, initialPhone, onClose, onSaved }: Props) {
  const { t } = useTranslation('customers')
  const existing = customer && customer !== 'new' ? customer : null
  return (
    <Modal open={!!customer} size="lg" title={existing ? t('form.editTitle') : t('form.addTitle')} onClose={onClose}>
      {customer && <CustomerForm key={existing?.id ?? 'new'} existing={existing} initialPhone={initialPhone} onClose={onClose} onSaved={onSaved} />}
    </Modal>
  )
}

function CustomerForm({ existing, initialPhone, onClose, onSaved }: { existing: Customer | null; initialPhone?: string; onClose: () => void; onSaved?: (c: Customer) => void }) {
  const { t } = useTranslation('customers')
  const toast = useToast()
  const save = useSaveCustomer()
  const company = useCurrentCompany()
  const countries = useCountries()
  const isIndia = company.data?.country === 'IN'
  const states = useIndiaStates(isIndia)
  const taxLabel = countries.data?.find((c) => c.code === company.data?.country)?.taxNumberLabel

  const { register, handleSubmit, formState, setError, control, setValue } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { ...toValues(existing), phone: existing?.phone ?? initialPhone ?? '' },
  })
  const { errors } = formState
  const addresses = useFieldArray({ control, name: 'addresses' })
  const [tags, taxNumber, defaultAddress] = useWatch({ control, name: ['tags', 'taxNumber', 'defaultAddress'] })
  const stateFromGstin = isIndia && GSTIN.test(taxNumber.trim().toUpperCase()) ? taxNumber.trim().slice(0, 2) : null

  const close = () => {
    if (!save.isPending) onClose()
  }

  const submit = handleSubmit((v) =>
    save.mutate(
      {
        id: existing?.id,
        name: v.name,
        phone: v.phone,
        alternatePhone: v.alternatePhone || undefined,
        email: v.email || undefined,
        taxNumber: v.taxNumber || undefined,
        stateCode: stateFromGstin ?? (v.stateCode || undefined),
        preferredLanguage: v.preferredLanguage || undefined,
        notes: v.notes.trim() || undefined,
        tags: v.tags,
        addresses: v.addresses.map((a, i) => ({
          id: a.id ?? null,
          label: a.label || null,
          line: a.line,
          city: a.city || null,
          postalCode: a.postalCode || null,
          isDefault: i === v.defaultAddress,
        })),
      },
      {
        onSuccess: (saved) => {
          toast.success(t(existing ? 'form.updated' : 'form.created', { name: saved.name }))
          onSaved?.(saved)
          onClose()
        },
        onError: (error) => applyServerErrors(error, setError, FIELDS),
      },
    ),
  )

  const removeAddress = (index: number) => {
    addresses.remove(index)
    if (defaultAddress >= index && defaultAddress > 0) setValue('defaultAddress', defaultAddress - 1)
  }

  const hasFieldErrors = Object.values(errors).some((e) => e?.type === 'server')
  const optional = t('optional')

  return (
    <form onSubmit={submit} noValidate className="space-y-5 text-ink">
      <FormError message={save.isError && !hasFieldErrors ? errorMessage(t, save.error) : null} />

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <div className="sm:col-span-2">
          <TextField label={t('fields.name')} autoComplete="off" autoFocus error={fieldError(t, errors.name)} {...register('name')} />
        </div>
        <TextField label={t('fields.phone')} type="tel" dir="ltr" hint={t('form.phoneHint')} error={fieldError(t, errors.phone)} {...register('phone')} />
        <TextField label={t('fields.alternatePhone')} optional={optional} type="tel" dir="ltr" error={fieldError(t, errors.alternatePhone)} {...register('alternatePhone')} />
        <TextField label={t('fields.email')} optional={optional} type="email" dir="ltr" error={fieldError(t, errors.email)} {...register('email')} />
        <SelectField label={t('fields.language')} optional={optional} error={fieldError(t, errors.preferredLanguage)} {...register('preferredLanguage')}>
          <option value="">{t('form.languageDefault')}</option>
          <option value="en">English</option>
          <option value="ar">العربية</option>
        </SelectField>
        {company.data?.taxMode !== 'None' && (
          <TextField
            label={taxLabel ? `${t('fields.taxNumber')} (${taxLabel})` : t('fields.taxNumber')}
            optional={optional}
            dir="ltr"
            hint={t('form.taxNumberHint')}
            error={fieldError(t, errors.taxNumber)}
            {...register('taxNumber')}
          />
        )}
        {isIndia && (
          <SelectField
            label={t('fields.state')}
            optional={optional}
            hint={stateFromGstin ? t('form.stateFromGstin') : t('form.stateHint')}
            disabled={!!stateFromGstin}
            error={fieldError(t, errors.stateCode)}
            {...(stateFromGstin ? { value: stateFromGstin, onChange: () => undefined } : register('stateCode'))}
          >
            <option value="">{t('form.statePlaceholder')}</option>
            {states.data?.map((s) => (
              <option key={s.code} value={s.code}>
                {s.code} · {s.name}
              </option>
            ))}
          </SelectField>
        )}
      </div>

      <TagInput tags={tags} onChange={(next) => setValue('tags', next, { shouldDirty: true })} error={fieldError(t, errors.tags)} />

      <fieldset>
        <div className="mb-2 flex items-center justify-between">
          <legend className="text-[13px] font-semibold text-ink">{t('fields.addresses')}</legend>
          <Button
            size="sm"
            variant="ghost"
            disabled={addresses.fields.length >= MAX_ADDRESSES}
            onClick={() => addresses.append({ id: null, label: '', line: '', city: '', postalCode: '' })}
          >
            <Plus size={14} strokeWidth={2} aria-hidden="true" />
            {t('form.addAddress')}
          </Button>
        </div>
        {addresses.fields.length === 0 && <p className="rounded-lg bg-gray-50 px-3 py-2 text-xs text-muted">{t('form.noAddresses')}</p>}
        <div className="space-y-3">
          {addresses.fields.map((field, index) => (
            <div key={field.id} className="rounded-lg border border-line p-3">
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-[140px_1fr]">
                <TextField label={t('fields.addressLabel')} placeholder={t('form.addressLabelPlaceholder')} error={fieldError(t, errors.addresses?.[index]?.label)} {...register(`addresses.${index}.label`)} />
                <TextField label={t('fields.addressLine')} error={fieldError(t, errors.addresses?.[index]?.line)} {...register(`addresses.${index}.line`)} />
                <TextField label={t('fields.city')} optional={optional} error={fieldError(t, errors.addresses?.[index]?.city)} {...register(`addresses.${index}.city`)} />
                <TextField label={t('fields.postalCode')} optional={optional} dir="ltr" error={fieldError(t, errors.addresses?.[index]?.postalCode)} {...register(`addresses.${index}.postalCode`)} />
              </div>
              <div className="mt-2 flex items-center justify-between">
                <label className="flex cursor-pointer items-center gap-2 text-xs text-ink">
                  <input type="radio" name="defaultAddress" checked={defaultAddress === index} onChange={() => setValue('defaultAddress', index)} className="size-4 accent-brand-600" />
                  {t('form.defaultAddress')}
                </label>
                <IconButton label={t('form.removeAddress')} onClick={() => removeAddress(index)} className="hover:text-red-600">
                  <Trash2 size={15} strokeWidth={1.75} />
                </IconButton>
              </div>
            </div>
          ))}
        </div>
      </fieldset>

      <div>
        <label htmlFor="customer-notes" className="text-[13px] font-medium text-ink">
          {t('fields.notes')} <span className="text-[11px] font-normal text-muted">{optional}</span>
        </label>
        <textarea
          id="customer-notes"
          rows={2}
          className="focus-ring mt-1.5 w-full rounded-lg border border-line px-3 py-2 text-[13px] text-ink"
          {...register('notes')}
        />
      </div>

      <div className="flex justify-end gap-3 border-t border-line pt-4">
        <Button variant="outline" onClick={close} disabled={save.isPending}>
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

/** Tags as chips: Enter or comma adds, Backspace on an empty input removes the last. Lower case, at most ten. */
function TagInput({ tags, onChange, error }: { tags: string[]; onChange: (tags: string[]) => void; error?: string }) {
  const { t } = useTranslation('customers')
  const [draft, setDraft] = useState('')

  const add = (value: string) => {
    const tag = value.trim().toLowerCase().slice(0, 32)
    if (tag && !tags.includes(tag) && tags.length < MAX_TAGS) onChange([...tags, tag])
    setDraft('')
  }

  const onKey = (e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Enter' || e.key === ',') {
      e.preventDefault()
      add(draft)
    } else if (e.key === 'Backspace' && !draft && tags.length) onChange(tags.slice(0, -1))
  }

  return (
    <div>
      <label htmlFor="customer-tags" className="text-[13px] font-medium text-ink">
        {t('fields.tags')} <span className="text-[11px] font-normal text-muted">{t('optional')}</span>
      </label>
      <div className="mt-1.5 flex min-h-9 flex-wrap items-center gap-1.5 rounded-lg border border-line px-2 py-1.5 focus-within:border-brand-500 focus-within:ring-2 focus-within:ring-brand-100">
        {tags.map((tag) => (
          <span key={tag} className="inline-flex items-center gap-1 rounded-md bg-brand-50 px-2 py-0.5 text-xs text-brand-700">
            {tag}
            <button type="button" aria-label={t('form.removeTag', { tag })} onClick={() => onChange(tags.filter((x) => x !== tag))} className="focus-ring rounded">
              <X size={12} strokeWidth={2} aria-hidden="true" />
            </button>
          </span>
        ))}
        <input
          id="customer-tags"
          value={draft}
          onChange={(e) => setDraft(e.target.value)}
          onKeyDown={onKey}
          onBlur={() => draft && add(draft)}
          disabled={tags.length >= MAX_TAGS}
          placeholder={tags.length ? '' : t('form.tagsPlaceholder')}
          aria-describedby="customer-tags-hint"
          className="min-w-24 flex-1 bg-transparent text-[13px] text-ink placeholder:text-muted focus:outline-none"
        />
      </div>
      <p id="customer-tags-hint" className={`mt-1 text-xs ${error ? 'text-red-600' : 'text-muted'}`}>
        {error ?? t('form.tagsHint')}
      </p>
    </div>
  )
}
