// "Create New Company" (spec 4.1 step 5), opened from the launcher: name, country (fills currency and timezone),
// industry, tax number (GSTIN in India, TRN in the GCC) and address. The new company comes with a head office, a
// trial and Inventory & Accounts; its session becomes the current one, so the launcher shows it selected.
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { Button, FormError, Modal, SelectField, Spinner, TextField, useToast } from '@/shared/ui'
import { useCountries, useCreateCompany, useIndustries } from './api'

const schema = z.object({
  name: z.string().trim().min(1, 'validation.required').max(200, 'validation.tooLong'),
  country: z.string().min(1, 'validation.required'),
  currency: z
    .string()
    .trim()
    .toUpperCase()
    .refine((v) => /^[A-Z]{3}$/.test(v), 'validation.currency'),
  timezone: z.string().trim().min(1, 'validation.required').max(64, 'validation.tooLong'),
  industry: z.string(),
  taxRegistrationNo: z.string().trim().max(32, 'validation.tooLong'),
  address: z.string().trim().max(500, 'validation.tooLong'),
})

type Values = z.infer<typeof schema>

const FIELDS = ['name', 'country', 'currency', 'timezone', 'industry', 'taxRegistrationNo', 'address'] as const

export function CreateCompanyModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { t } = useTranslation('companies')
  const toast = useToast()
  const countries = useCountries()
  const industries = useIndustries()
  const create = useCreateCompany()

  const { register, handleSubmit, formState, setError, setValue, control, reset } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { name: '', country: '', currency: '', timezone: '', industry: '', taxRegistrationNo: '', address: '' },
  })
  const { errors } = formState
  const countryCode = useWatch({ control, name: 'country' })
  const country = countries.data?.find((c) => c.code === countryCode)

  const close = () => {
    if (create.isPending) return
    reset()
    create.reset()
    onClose()
  }

  const submit = handleSubmit((values) =>
    create.mutate(
      {
        name: values.name,
        country: values.country,
        currency: values.currency,
        timezone: values.timezone,
        industry: values.industry || undefined,
        taxRegistrationNo: values.taxRegistrationNo || undefined,
        address: values.address || undefined,
      },
      {
        onSuccess: ({ company }) => {
          toast.success(t('create.created', { name: company.name }))
          reset()
          create.reset()
          onClose()
        },
        onError: (error) => applyServerErrors(error, setError, FIELDS),
      },
    ),
  )

  const formMessage = create.isError && !Object.values(errors).some((e) => e?.type === 'server') ? errorMessage(t, create.error) : null
  const optional = t('create.optional')

  return (
    <Modal
      open={open}
      onClose={close}
      size="lg"
      title={t('create.title')}
      footer={
        <>
          <Button variant="outline" onClick={close} disabled={create.isPending}>
            {t('create.cancel')}
          </Button>
          <Button type="submit" form="create-company" disabled={create.isPending}>
            {create.isPending && <Spinner />}
            {create.isPending ? t('create.submitting') : t('create.submit')}
          </Button>
        </>
      }
    >
      <p className="-mt-1 mb-4">{t('create.subtitle')}</p>
      <form id="create-company" onSubmit={submit} noValidate className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <div className="sm:col-span-2">
          <FormError message={formMessage} />
        </div>
        <div className="sm:col-span-2">
          <TextField label={t('create.name')} placeholder={t('create.namePlaceholder')} autoComplete="organization" error={fieldError(t, errors.name)} {...register('name')} />
        </div>
        <SelectField
          label={t('create.country')}
          error={fieldError(t, errors.country)}
          {...register('country', {
            onChange: (e: { target: { value: string } }) => {
              const picked = countries.data?.find((c) => c.code === e.target.value)
              if (!picked) return
              setValue('currency', picked.currency, { shouldValidate: formState.isSubmitted })
              setValue('timezone', picked.timezone, { shouldValidate: formState.isSubmitted })
            },
          })}
        >
          <option value="">{t('create.countryPlaceholder')}</option>
          {countries.data?.map((c) => (
            <option key={c.code} value={c.code}>
              {t(`countries.${c.code}`, { defaultValue: c.name })}
            </option>
          ))}
        </SelectField>
        <SelectField label={t('create.industry')} optional={optional} error={fieldError(t, errors.industry)} {...register('industry')}>
          <option value="">{t('create.industryPlaceholder')}</option>
          {industries.data?.map((key) => (
            <option key={key} value={key}>
              {t(`industries.${key}`, { defaultValue: key })}
            </option>
          ))}
        </SelectField>
        <TextField label={t('create.currency')} dir="ltr" maxLength={3} hint={t('create.currencyHint')} error={fieldError(t, errors.currency)} {...register('currency')} />
        <TextField label={t('create.timezone')} dir="ltr" error={fieldError(t, errors.timezone)} {...register('timezone')} />
        <div className="sm:col-span-2">
          <TextField
            label={country ? `${t('create.taxNumber')} (${country.taxNumberLabel})` : t('create.taxNumber')}
            optional={optional}
            dir="ltr"
            hint={t('create.taxNumberHint')}
            error={fieldError(t, errors.taxRegistrationNo)}
            {...register('taxRegistrationNo')}
          />
        </div>
        <div className="sm:col-span-2">
          <TextField
            label={t('create.address')}
            optional={optional}
            placeholder={t('create.addressPlaceholder')}
            autoComplete="street-address"
            error={fieldError(t, errors.address)}
            {...register('address')}
          />
        </div>
      </form>
    </Modal>
  )
}
