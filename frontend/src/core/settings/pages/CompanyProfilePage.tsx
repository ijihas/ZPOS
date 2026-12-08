// Business profile (spec 5.1): logo, name, industry, contact details, tax registration (GSTIN/TRN; in India the GST
// state follows the GSTIN), currency, timezone and default language. Country and company code are fixed.
import { zodResolver } from '@hookform/resolvers/zod'
import { ImageUp, Trash2 } from 'lucide-react'
import { useRef, type ChangeEvent } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import { useCountries, useIndustries } from '@/core/companies/api'
import { useBranches } from '@/core/settings/api'
import { useCompanyProfile, useIndiaStates, useRemoveLogo, useUpdateCompanyProfile, useUploadLogo, type CompanyProfile } from '@/core/settings/companySettingsApi'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { Button, FormError, PageHeader, SelectField, Skeleton, Spinner, TextField, useToast } from '@/shared/ui'

const MAX_LOGO_BYTES = 512 * 1024
const LOGO_TYPES = ['image/png', 'image/jpeg', 'image/webp']
const GSTIN = /^\d{2}[A-Z]{5}\d{4}[A-Z][1-9A-Z]Z[0-9A-Z]$/

const schema = z.object({
  name: z.string().trim().min(1, 'validation.required').max(200, 'validation.tooLong'),
  industry: z.string(),
  currency: z
    .string()
    .trim()
    .toUpperCase()
    .refine((v) => /^[A-Z]{3}$/.test(v), 'validation.currency'),
  timezone: z.string().trim().min(1, 'validation.required').max(64, 'validation.tooLong'),
  defaultLanguage: z.enum(['en', 'ar']),
  address: z.string().trim().max(500, 'validation.tooLong'),
  phone: z.string().trim().max(32, 'validation.tooLong'),
  email: z.union([z.literal(''), z.email('validation.email')]),
  taxRegistrationNo: z.string().trim().toUpperCase().max(32, 'validation.tooLong'),
  stateCode: z.string(),
})

type Values = z.infer<typeof schema>

const FIELDS = ['name', 'industry', 'currency', 'timezone', 'defaultLanguage', 'address', 'phone', 'email', 'taxRegistrationNo', 'stateCode'] as const

const toValues = (p: CompanyProfile): Values => ({
  name: p.name,
  industry: p.industry ?? '',
  currency: p.currency,
  timezone: p.timezone,
  defaultLanguage: p.defaultLanguage === 'ar' ? 'ar' : 'en',
  address: p.address ?? '',
  phone: p.phone ?? '',
  email: p.email ?? '',
  taxRegistrationNo: p.taxRegistrationNo ?? '',
  stateCode: p.stateCode ?? '',
})

export default function CompanyProfilePage() {
  const { t } = useTranslation('settings')
  const profile = useCompanyProfile()

  return (
    <section>
      <PageHeader title={t('company.title')} description={t('company.description')} />
      {profile.isPending ? (
        <div className="space-y-3 rounded-xl border border-line bg-white p-5">
          <Skeleton className="h-16 w-16 rounded-xl" />
          <Skeleton className="h-9 w-full" />
          <Skeleton className="h-9 w-2/3" />
        </div>
      ) : profile.isError ? (
        <FormError message={errorMessage(t, profile.error)} />
      ) : (
        <div className="space-y-5">
          <LogoCard profile={profile.data} />
          <ProfileForm profile={profile.data} />
        </div>
      )}
    </section>
  )
}

function LogoCard({ profile }: { profile: CompanyProfile }) {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const input = useRef<HTMLInputElement>(null)
  const upload = useUploadLogo()
  const remove = useRemoveLogo()
  const busy = upload.isPending || remove.isPending

  const onFile = (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0]
    e.target.value = ''
    if (!file) return
    if (!LOGO_TYPES.includes(file.type)) return toast.error(t('company.logoFormat'))
    if (file.size > MAX_LOGO_BYTES) return toast.error(t('company.logoTooLarge'))
    upload.mutate(file, { onSuccess: () => toast.success(t('company.logoUploaded')), onError: (error) => toast.error(errorMessage(t, error)) })
  }

  const initials = profile.name
    .split(/\s+/)
    .map((w) => w[0])
    .slice(0, 2)
    .join('')
    .toUpperCase()

  return (
    <div className="flex flex-col gap-4 rounded-xl border border-line bg-white p-5 sm:flex-row sm:items-center">
      {profile.logoUrl ? (
        <img src={profile.logoUrl} alt={t('company.logoAlt', { name: profile.name })} className="size-16 shrink-0 rounded-xl border border-line object-contain p-1" />
      ) : (
        <span aria-hidden="true" className="flex size-16 shrink-0 items-center justify-center rounded-xl bg-brand-50 text-lg font-semibold text-brand-700">
          {initials}
        </span>
      )}
      <div className="min-w-0 flex-1">
        <p className="text-[13px] font-semibold text-ink">{t('company.logo')}</p>
        <p className="mt-0.5 text-xs text-muted">{t('company.logoHint')}</p>
      </div>
      <div className="flex gap-2">
        <input ref={input} type="file" accept={LOGO_TYPES.join(',')} className="sr-only" tabIndex={-1} aria-hidden="true" onChange={onFile} />
        <Button variant="outline" onClick={() => input.current?.click()} disabled={busy}>
          {upload.isPending ? <Spinner /> : <ImageUp size={16} strokeWidth={1.75} aria-hidden="true" />}
          {profile.logoUrl ? t('company.replaceLogo') : t('company.uploadLogo')}
        </Button>
        {profile.logoUrl && (
          <Button
            variant="ghost"
            disabled={busy}
            onClick={() => remove.mutate(undefined, { onSuccess: () => toast.success(t('company.logoRemoved')), onError: (error) => toast.error(errorMessage(t, error)) })}
          >
            <Trash2 size={16} strokeWidth={1.75} aria-hidden="true" />
            {t('company.removeLogo')}
          </Button>
        )}
      </div>
    </div>
  )
}

function ProfileForm({ profile }: { profile: CompanyProfile }) {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const save = useUpdateCompanyProfile()
  const countries = useCountries()
  const industries = useIndustries()
  const branches = useBranches()
  const isIndia = profile.country === 'IN'
  const states = useIndiaStates(isIndia)
  const country = countries.data?.find((c) => c.code === profile.country)
  const headOffice = branches.data?.find((b) => b.isHeadOffice)

  const { register, handleSubmit, formState, setError, control, reset } = useForm<Values>({ resolver: zodResolver(schema), values: toValues(profile) })
  const { errors, isDirty } = formState
  const taxNumber = useWatch({ control, name: 'taxRegistrationNo' })
  // India: a valid GSTIN fixes the state (its first two digits).
  const stateFromGstin = isIndia && GSTIN.test(taxNumber.trim().toUpperCase()) ? taxNumber.trim().slice(0, 2) : null

  const submit = handleSubmit((v) =>
    save.mutate(
      {
        name: v.name,
        industry: v.industry || undefined,
        currency: v.currency,
        timezone: v.timezone,
        defaultLanguage: v.defaultLanguage,
        address: v.address || undefined,
        phone: v.phone || undefined,
        email: v.email || undefined,
        taxRegistrationNo: v.taxRegistrationNo || undefined,
        stateCode: stateFromGstin ?? (v.stateCode || undefined),
      },
      {
        onSuccess: (saved) => {
          reset(toValues(saved))
          toast.success(t('company.saved'))
        },
        onError: (error) => applyServerErrors(error, setError, FIELDS),
      },
    ),
  )

  const hasFieldErrors = Object.values(errors).some((e) => e?.type === 'server')
  const optional = t('optional')

  return (
    <form onSubmit={submit} noValidate className="rounded-xl border border-line bg-white">
      <div className="space-y-6 p-5">
        <FormError message={save.isError && !hasFieldErrors ? errorMessage(t, save.error) : null} />

        <fieldset className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <legend className="mb-3 text-[13px] font-semibold text-ink">{t('company.identity')}</legend>
          <TextField label={t('company.name')} autoComplete="organization" error={fieldError(t, errors.name)} {...register('name')} />
          <SelectField label={t('company.industry')} optional={optional} error={fieldError(t, errors.industry)} {...register('industry')}>
            <option value="">{t('create.industryPlaceholder', { ns: 'companies' })}</option>
            {industries.data?.map((key) => (
              <option key={key} value={key}>
                {t(`industries.${key}`, { ns: 'companies', defaultValue: key })}
              </option>
            ))}
          </SelectField>
          <ReadOnly label={t('company.code')} value={profile.code} />
          <ReadOnly label={t('company.country')} value={t(`countries.${profile.country}`, { ns: 'companies', defaultValue: profile.country })} />
          <ReadOnly label={t('company.headOffice')} value={headOffice ? `${headOffice.name} (${headOffice.code})` : '—'} />
        </fieldset>

        <fieldset className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <legend className="mb-3 text-[13px] font-semibold text-ink">{t('company.contact')}</legend>
          <TextField label={t('company.phone')} optional={optional} type="tel" dir="ltr" autoComplete="tel" error={fieldError(t, errors.phone)} {...register('phone')} />
          <TextField label={t('company.email')} optional={optional} type="email" dir="ltr" autoComplete="email" error={fieldError(t, errors.email)} {...register('email')} />
          <div className="sm:col-span-2">
            <TextField label={t('company.address')} optional={optional} autoComplete="street-address" error={fieldError(t, errors.address)} {...register('address')} />
          </div>
        </fieldset>

        <fieldset className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <legend className="mb-3 text-[13px] font-semibold text-ink">{t('company.taxSection')}</legend>
          <TextField
            label={country ? `${t('company.taxNumber')} (${country.taxNumberLabel})` : t('company.taxNumber')}
            optional={optional}
            dir="ltr"
            hint={isIndia ? t('company.gstinHint') : t('company.trnHint')}
            error={fieldError(t, errors.taxRegistrationNo)}
            {...register('taxRegistrationNo')}
          />
          {isIndia && (
            <SelectField
              label={t('company.state')}
              hint={stateFromGstin ? t('company.stateFromGstin') : t('company.stateHint')}
              disabled={!!stateFromGstin}
              error={fieldError(t, errors.stateCode)}
              {...(stateFromGstin ? { value: stateFromGstin, onChange: () => undefined } : register('stateCode'))}
            >
              <option value="">{t('company.statePlaceholder')}</option>
              {states.data?.map((s) => (
                <option key={s.code} value={s.code}>
                  {s.code} · {s.name}
                </option>
              ))}
            </SelectField>
          )}
        </fieldset>

        <fieldset className="grid grid-cols-1 gap-4 sm:grid-cols-3">
          <legend className="mb-3 text-[13px] font-semibold text-ink">{t('company.regional')}</legend>
          <TextField label={t('company.currency')} dir="ltr" maxLength={3} error={fieldError(t, errors.currency)} {...register('currency')} />
          <TextField label={t('company.timezone')} dir="ltr" error={fieldError(t, errors.timezone)} {...register('timezone')} />
          <SelectField label={t('company.language')} error={fieldError(t, errors.defaultLanguage)} {...register('defaultLanguage')}>
            <option value="en">English</option>
            <option value="ar">العربية</option>
          </SelectField>
        </fieldset>
      </div>
      <div className="flex justify-end gap-3 border-t border-line px-5 py-3">
        <Button variant="outline" disabled={!isDirty || save.isPending} onClick={() => reset(toValues(profile))}>
          {t('actions.reset', { ns: 'common' })}
        </Button>
        <Button type="submit" disabled={!isDirty || save.isPending}>
          {save.isPending && <Spinner />}
          {t('actions.save', { ns: 'common' })}
        </Button>
      </div>
    </form>
  )
}

function ReadOnly({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <p className="text-[13px] font-medium text-ink">{label}</p>
      <p className="mt-1.5 flex h-9 items-center rounded-lg bg-gray-50 px-3 text-[13px] text-muted">{value}</p>
    </div>
  )
}
