// Onboarding wizard (spec 4.1): 1) company name + business type, 2) country, currency, timezone, tax number,
// 3) done. Used after sign-up and for "Create New Company". Only Laundry can be chosen; other types are "Coming soon".
import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeft, ArrowRight, Check, CircleCheck, Dumbbell, ShoppingCart, Truck, Utensils, WashingMachine, type LucideIcon } from 'lucide-react'
import { useMemo, useState, type FormEvent } from 'react'
import { useForm, useWatch, type FieldPath } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { z } from 'zod'
import { appPath } from '@/core/dashboard/components/appVisuals'
import type { BusinessType, Company } from '@/core/dashboard/data/types'
import { useMyCompanies } from '@/core/dashboard/hooks/useDashboard'
import { isApiError } from '@/shared/api/client'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { Button, FormError, LanguageSwitch, SelectField, Skeleton, Spinner, StatusBadge, TextField } from '@/shared/ui'
import { useBusinessTypes, useCountries, useCreateCompany } from './api'

const schema = z.object({
  name: z.string().trim().min(1, 'validation.required').max(200, 'validation.tooLong'),
  businessType: z.enum(['Laundry', 'Supermarket', 'Restaurant', 'Gym', 'VanSales'], 'validation.chooseBusinessType'),
  country: z.string().min(1, 'validation.required'),
  currency: z.string().trim().toUpperCase().regex(/^[A-Z]{3}$/, 'validation.currency'),
  timezone: z.string().min(1, 'validation.required'),
  taxRegistrationNo: z.string().trim().max(32, 'validation.tooLong'),
})

type Values = z.input<typeof schema>

const STEP_FIELDS: FieldPath<Values>[][] = [['name', 'businessType'], ['country', 'currency', 'timezone', 'taxRegistrationNo']]
const ALL_FIELDS = STEP_FIELDS.flat()

const businessIcons: Record<BusinessType, LucideIcon> = {
  Laundry: WashingMachine,
  Supermarket: ShoppingCart,
  Restaurant: Utensils,
  Gym: Dumbbell,
  VanSales: Truck,
}

/** Every IANA zone the browser knows, so a company can pick another one than its country's default. */
const allTimeZones = (() => {
  try {
    return Intl.supportedValuesOf('timeZone')
  } catch {
    return []
  }
})()

export default function OnboardingPage() {
  const { t, i18n } = useTranslation('onboarding')
  const navigate = useNavigate()
  const companies = useMyCompanies()
  const countries = useCountries()
  const businessTypes = useBusinessTypes()
  const create = useCreateCompany()
  const [step, setStep] = useState(0)
  const [created, setCreated] = useState<Company | null>(null)

  const { register, control, handleSubmit, formState, setError, setValue, trigger } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { name: '', country: '', currency: '', timezone: '', taxRegistrationNo: '' },
  })
  const { errors } = formState
  const [businessType, country, timezone] = useWatch({ control, name: ['businessType', 'country', 'timezone'] })

  const timeZones = useMemo(() => (timezone && !allTimeZones.includes(timezone) ? [timezone, ...allTimeZones] : allTimeZones), [timezone])

  // Currency and timezone follow the country (both stay editable).
  const chooseCountry = (code: string) => {
    const profile = countries.data?.find((c) => c.code === code)
    setValue('country', code, { shouldValidate: formState.isSubmitted })
    if (profile) {
      setValue('currency', profile.currency, { shouldValidate: true })
      setValue('timezone', profile.timezone, { shouldValidate: true })
    }
  }

  const next = async () => {
    if (await trigger(STEP_FIELDS[0])) setStep(1)
  }
  const goNext = (e: FormEvent) => {
    e.preventDefault()
    void next()
  }

  const submit = handleSubmit((values) => {
    const output = schema.parse(values)
    create.mutate(
      { ...output, taxRegistrationNo: output.taxRegistrationNo || undefined, defaultLanguage: i18n.resolvedLanguage === 'ar' ? 'ar' : 'en' },
      {
        onSuccess: (company) => {
          setCreated(company)
          setStep(2)
        },
        onError: (error) => {
          applyServerErrors(error, setError, ALL_FIELDS)
          // A problem with the name or business type is fixed on the first step.
          if (isApiError(error) && STEP_FIELDS[0].some((f) => error.fieldError(f))) setStep(0)
        },
      },
    )
  })

  const hasCompanies = (companies.data?.length ?? 0) > 0
  const steps = [t('steps.company'), t('steps.location'), t('steps.done')]
  const hasFieldErrors = Object.values(errors).some((e) => e?.type === 'server')

  return (
    <div className="flex min-h-full flex-col bg-page">
      <header className="flex h-14 items-center justify-between border-b border-line bg-white px-4 sm:px-6">
        <span className="text-sm font-semibold text-ink">{t('topBar.brand', { ns: 'dashboard' })}</span>
        <div className="flex items-center gap-3">
          <LanguageSwitch />
          {hasCompanies && step < 2 && (
            <Link to="/" className="focus-ring rounded text-[13px] font-medium text-muted hover:text-ink">
              {t('cancel')}
            </Link>
          )}
        </div>
      </header>

      <main className="flex flex-1 justify-center px-4 py-8">
        <div className="w-full max-w-xl">
          <ol className="mb-5 flex items-center gap-2" aria-label={t('progress')}>
            {steps.map((label, i) => (
              <li key={label} aria-current={i === step ? 'step' : undefined} className="flex flex-1 items-center gap-2">
                <span
                  className={`flex size-6 shrink-0 items-center justify-center rounded-full text-[11px] font-semibold ${
                    i < step ? 'bg-brand-600 text-white' : i === step ? 'border-2 border-brand-600 text-brand-700' : 'border border-line bg-white text-muted'
                  }`}
                >
                  {i < step ? <Check size={12} strokeWidth={3} aria-hidden="true" /> : i + 1}
                </span>
                <span className={`truncate text-xs ${i === step ? 'font-semibold text-ink' : 'text-muted'}`}>{label}</span>
                {i < steps.length - 1 && <span aria-hidden="true" className="h-px flex-1 bg-line" />}
              </li>
            ))}
          </ol>

          <div className="rounded-xl border border-line bg-white p-6">
            {step === 2 && created ? (
              <Done company={created} onOpen={() => navigate(appPath('laundry'), { replace: true })} onLauncher={() => navigate('/', { replace: true })} />
            ) : (
              <form onSubmit={step === 0 ? goNext : submit} noValidate className="space-y-5">
                <div>
                  <h1 className="text-lg font-bold text-ink">{step === 0 ? t('company.title') : t('location.title')}</h1>
                  <p className="mt-1 text-[13px] text-muted">{step === 0 ? t('company.subtitle') : t('location.subtitle')}</p>
                </div>

                <FormError message={create.isError && !hasFieldErrors ? errorMessage(t, create.error) : null} />

                {step === 0 && (
                  <>
                    <TextField label={t('fields.name')} placeholder={t('fields.namePlaceholder')} autoComplete="organization" autoFocus error={fieldError(t, errors.name)} {...register('name')} />

                    <fieldset aria-describedby={errors.businessType ? 'business-type-error' : undefined}>
                      <legend className="text-[13px] font-medium text-ink">{t('fields.businessType')}</legend>
                      <div className="mt-2 grid grid-cols-1 gap-2 sm:grid-cols-2">
                        {businessTypes.isPending
                          ? Array.from({ length: 4 }, (_, i) => <Skeleton key={i} className="h-14 rounded-lg" />)
                          : businessTypes.data?.map(({ type, comingSoon }) => {
                              const Icon = businessIcons[type]
                              const checked = businessType === type
                              return (
                                <label
                                  key={type}
                                  className={`relative flex items-center gap-3 rounded-lg border p-3 transition-colors has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-brand-500 has-[:focus-visible]:ring-offset-2 ${
                                    comingSoon
                                      ? 'cursor-not-allowed border-line bg-gray-50'
                                      : checked
                                        ? 'cursor-pointer border-brand-500 bg-brand-50/50'
                                        : 'cursor-pointer border-line hover:border-gray-300'
                                  }`}
                                >
                                  <input type="radio" value={type} disabled={comingSoon} className="sr-only" {...register('businessType')} />
                                  <span aria-hidden="true" className={`flex size-8 shrink-0 items-center justify-center rounded-lg ${comingSoon ? 'bg-gray-100 text-muted' : 'bg-brand-50 text-brand-600'}`}>
                                    <Icon size={16} strokeWidth={1.75} />
                                  </span>
                                  <span className={`min-w-0 flex-1 text-[13px] font-semibold ${comingSoon ? 'text-muted' : 'text-ink'}`}>
                                    {t(`businessTypes.${type}`, { ns: 'dashboard' })}
                                  </span>
                                  {comingSoon ? (
                                    <StatusBadge tone="info" label={t('status.ComingSoon', { ns: 'dashboard' })} />
                                  ) : (
                                    checked && <CircleCheck size={16} strokeWidth={2} aria-hidden="true" className="text-brand-600" />
                                  )}
                                </label>
                              )
                            })}
                      </div>
                      {errors.businessType && (
                        <p id="business-type-error" className="mt-1.5 text-xs text-red-600">
                          {fieldError(t, errors.businessType)}
                        </p>
                      )}
                    </fieldset>
                  </>
                )}

                {step === 1 && (
                  <>
                    <SelectField
                      label={t('fields.country')}
                      autoFocus
                      error={fieldError(t, errors.country)}
                      disabled={countries.isPending}
                      {...register('country', { onChange: (e) => chooseCountry(e.target.value) })}
                    >
                      <option value="">{t('fields.countryPlaceholder')}</option>
                      {countries.data?.map((c) => (
                        <option key={c.code} value={c.code}>
                          {t(`countries.${c.code}`, { defaultValue: c.name })}
                        </option>
                      ))}
                    </SelectField>
                    <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                      <TextField
                        label={t('fields.currency')}
                        hint={t('fields.currencyHint')}
                        maxLength={3}
                        dir="ltr"
                        className="uppercase"
                        disabled={!country}
                        error={fieldError(t, errors.currency)}
                        {...register('currency')}
                      />
                      <SelectField label={t('fields.timezone')} dir="ltr" disabled={!country} error={fieldError(t, errors.timezone)} {...register('timezone')}>
                        {timeZones.map((zone) => (
                          <option key={zone} value={zone}>
                            {zone}
                          </option>
                        ))}
                      </SelectField>
                    </div>
                    <TextField
                      label={t('fields.taxNumber')}
                      optional={t('optional')}
                      hint={t(country === 'IN' ? 'fields.taxNumberHintIN' : 'fields.taxNumberHint')}
                      dir="ltr"
                      error={fieldError(t, errors.taxRegistrationNo)}
                      {...register('taxRegistrationNo')}
                    />
                  </>
                )}

                <div className="flex items-center justify-between gap-3 pt-1">
                  {step === 1 ? (
                    <Button variant="outline" onClick={() => setStep(0)} disabled={create.isPending}>
                      <ArrowLeft size={16} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
                      {t('back')}
                    </Button>
                  ) : (
                    <span />
                  )}
                  <Button type="submit" disabled={create.isPending}>
                    {create.isPending && <Spinner />}
                    {step === 0 ? t('next') : create.isPending ? t('creating') : t('create')}
                    {step === 0 && <ArrowRight size={16} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />}
                  </Button>
                </div>
              </form>
            )}
          </div>
        </div>
      </main>
    </div>
  )
}

function Done({ company, onOpen, onLauncher }: { company: Company; onOpen: () => void; onLauncher: () => void }) {
  const { t } = useTranslation('onboarding')
  const trialDays = company.subscription?.daysLeft
  return (
    <div className="flex flex-col items-center text-center">
      <span aria-hidden="true" className="flex size-12 items-center justify-center rounded-full bg-emerald-50 text-emerald-600">
        <CircleCheck size={24} strokeWidth={1.75} />
      </span>
      <h1 className="mt-3 text-lg font-bold text-ink">{t('done.title', { name: company.name })}</h1>
      <p role="status" className="mt-1 max-w-sm text-[13px] text-muted">
        {t('done.body', { code: company.code })}
      </p>
      <ul className="mt-4 w-full max-w-sm space-y-1.5 text-start text-[13px] text-ink">
        {[t('done.headOffice'), t('done.app', { app: t('apps.laundry.name', { ns: 'dashboard' }) }), trialDays != null ? t('done.trial', { count: trialDays }) : null]
          .filter(Boolean)
          .map((line) => (
            <li key={line} className="flex items-start gap-2">
              <Check size={14} strokeWidth={2.5} aria-hidden="true" className="mt-0.5 shrink-0 text-emerald-600" />
              {line}
            </li>
          ))}
      </ul>
      <div className="mt-6 flex flex-wrap justify-center gap-3">
        <Button variant="outline" onClick={onLauncher}>
          {t('done.launcher')}
        </Button>
        <Button onClick={onOpen}>{t('done.open', { app: t('apps.laundry.name', { ns: 'dashboard' }) })}</Button>
      </div>
    </div>
  )
}
