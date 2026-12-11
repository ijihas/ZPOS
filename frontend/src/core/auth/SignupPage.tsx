// Sign up (spec 4.1, Figma "Complete Your Account"): business name, email, phone with country code, WhatsApp,
// password with strength meter, optional referral code. No company yet: that is created from the launcher.
// While the account is created a "Setting up" dialog shows (at least a second), then "Account Created".
import { zodResolver } from '@hookform/resolvers/zod'
import { Building2, Gift, Mail } from 'lucide-react'
import { useCallback, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { z } from 'zod'
import { featureFlags } from '@/shared/featureFlags'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { passwordSchema } from '@/shared/password'
import { guessDialCode, normalizePhone } from '@/shared/phone'
import { Checkbox, FormError } from '@/shared/ui'
import { useSignup } from './api'
import { AuthLayout } from './AuthLayout'
import { IconInput, OptionalBadge, PasswordInput, PasswordStrength, PhoneInput, SubmitButton, type SubmitState } from './components/AccountFields'
import { SignupStatusDialog, type SignupStatus } from './components/SignupStatusDialog'

const REFERRAL = /^[A-Za-z0-9]{4,20}$/
const MIN_SETUP_MS = 1000

const schema = z
  .object({
    businessName: z.string().trim().min(1, 'validation.required').max(200, 'validation.tooLong'),
    email: z.string().trim().min(1, 'validation.required').pipe(z.email('validation.email')),
    phoneCountryCode: z.string(),
    phone: z.string().trim().min(1, 'validation.required'),
    whatsAppSameAsPhone: z.boolean(),
    whatsAppCountryCode: z.string(),
    whatsAppNumber: z.string().trim(),
    password: passwordSchema,
    confirmPassword: z.string().min(1, 'validation.required'),
    referralCode: z.string().trim().refine((v) => !v || REFERRAL.test(v), 'validation.referralCode'),
  })
  .refine((v) => normalizePhone(v.phoneCountryCode, v.phone) !== null, { message: 'validation.phone', path: ['phone'] })
  .refine((v) => v.whatsAppSameAsPhone || !v.whatsAppNumber || normalizePhone(v.whatsAppCountryCode, v.whatsAppNumber) !== null, {
    message: 'validation.phone',
    path: ['whatsAppNumber'],
  })
  .refine((v) => v.password === v.confirmPassword, { message: 'validation.passwordMismatch', path: ['confirmPassword'] })

type Values = z.infer<typeof schema>

const FIELDS = ['businessName', 'email', 'phoneCountryCode', 'phone', 'whatsAppCountryCode', 'whatsAppNumber', 'password', 'confirmPassword', 'referralCode'] as const

/** Resolves with the promise's value, but not before ms have passed (so the "Setting up" dialog does not flash). */
async function atLeast<T>(promise: Promise<T>, ms: number): Promise<T> {
  const [value] = await Promise.all([promise, new Promise((resolve) => setTimeout(resolve, ms))])
  return value
}

export default function SignupPage() {
  const { t, i18n } = useTranslation('auth')
  const navigate = useNavigate()
  const signup = useSignup()
  const [status, setStatus] = useState<SignupStatus>('closed')
  const [appliedReferral, setAppliedReferral] = useState<string | null>(null)
  const [dialCode] = useState(guessDialCode)

  const { register, handleSubmit, formState, setError, setValue, control, trigger, clearErrors } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: {
      businessName: '',
      email: '',
      phoneCountryCode: dialCode,
      phone: '',
      whatsAppSameAsPhone: true,
      whatsAppCountryCode: dialCode,
      whatsAppNumber: '',
      password: '',
      confirmPassword: '',
      referralCode: '',
    },
  })
  const { errors } = formState
  const [phoneCountryCode, phone, sameAsPhone, whatsAppCountryCode, password, referralCode] = useWatch({
    control,
    name: ['phoneCountryCode', 'phone', 'whatsAppSameAsPhone', 'whatsAppCountryCode', 'password', 'referralCode'],
  })

  const submit = handleSubmit(async (values) => {
    setStatus('settingUp')
    try {
      const request = signup.mutateAsync({
        businessName: values.businessName,
        email: values.email,
        phoneCountryCode: values.phoneCountryCode,
        phone: values.phone,
        whatsAppSameAsPhone: values.whatsAppSameAsPhone,
        whatsAppCountryCode: values.whatsAppSameAsPhone ? undefined : values.whatsAppCountryCode,
        whatsAppNumber: values.whatsAppSameAsPhone ? undefined : values.whatsAppNumber || undefined,
        password: values.password,
        confirmPassword: values.confirmPassword,
        referralCode: values.referralCode ? values.referralCode.toUpperCase() : undefined,
        preferredLanguage: i18n.resolvedLanguage === 'ar' ? 'ar' : 'en',
      })
      await atLeast(request, MIN_SETUP_MS)
      setStatus('created')
    } catch (error) {
      // Keep what was typed: close the dialog and put the server's errors on the fields.
      setStatus('closed')
      applyServerErrors(error, setError, FIELDS)
    }
  })

  const applyReferral = async () => {
    if (!referralCode.trim() || !(await trigger('referralCode'))) return
    setAppliedReferral(referralCode.trim().toUpperCase())
  }

  const goToDashboard = useCallback(() => void navigate('/', { replace: true }), [navigate])

  // Field errors from the server are shown on the fields; anything else (e.g. server down) above the form.
  const formMessage =
    signup.isError && status === 'closed' && !Object.values(errors).some((e) => e?.type === 'server') ? errorMessage(t, signup.error) : null
  const submitState: SubmitState = status === 'created' ? 'success' : status === 'settingUp' ? 'loading' : 'idle'

  return (
    <AuthLayout
      width="lg"
      title={t('signup.title')}
      subtitle={t('signup.subtitle')}
      footer={
        <>
          {t('signup.haveAccount')}{' '}
          <Link to="/login" className="focus-ring rounded font-semibold text-brand-600 hover:text-brand-700">
            {t('signup.signIn')}
          </Link>
        </>
      }
    >
      <form onSubmit={submit} noValidate className="flex flex-col gap-4">
        <FormError message={formMessage} />
        <div className="flex flex-col gap-3">
          <IconInput
            label={t('fields.businessName')}
            icon={Building2}
            placeholder={t('fields.businessNamePlaceholder')}
            autoComplete="organization"
            autoFocus
            error={fieldError(t, errors.businessName)}
            {...register('businessName')}
          />
          <IconInput
            label={t('fields.email')}
            icon={Mail}
            type="email"
            dir="ltr"
            placeholder={t('fields.emailPlaceholder')}
            autoComplete="email"
            badge={featureFlags.emailVerification ? <OptionalBadge label={t('fields.emailVerified')} /> : undefined}
            error={fieldError(t, errors.email)}
            {...register('email')}
          />
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <PhoneInput
              label={t('fields.phone')}
              dialCode={phoneCountryCode}
              onDialCodeChange={(code) => {
                setValue('phoneCountryCode', code)
                if (phone) void trigger('phone')
              }}
              placeholder={t('fields.phonePlaceholder')}
              autoComplete="tel-national"
              error={fieldError(t, errors.phone ?? errors.phoneCountryCode)}
              {...register('phone')}
            />
            <div className="flex flex-col gap-1.5">
              {sameAsPhone ? (
                <PhoneInput label={t('fields.whatsApp')} dialCode={phoneCountryCode} onDialCodeChange={() => undefined} value={phone} disabled readOnly />
              ) : (
                <PhoneInput
                  label={t('fields.whatsApp')}
                  dialCode={whatsAppCountryCode}
                  onDialCodeChange={(code) => setValue('whatsAppCountryCode', code)}
                  placeholder={t('fields.phonePlaceholder')}
                  autoComplete="off"
                  error={fieldError(t, errors.whatsAppNumber ?? errors.whatsAppCountryCode)}
                  {...register('whatsAppNumber')}
                />
              )}
              <Checkbox
                label={<span className="text-[11px] text-slate-600">{t('fields.sameAsPhone')}</span>}
                className="items-center"
                {...register('whatsAppSameAsPhone', {
                  onChange: (e: { target: { checked: boolean } }) => {
                    if (!e.target.checked) setValue('whatsAppCountryCode', phoneCountryCode)
                    clearErrors(['whatsAppNumber', 'whatsAppCountryCode'])
                  },
                })}
              />
            </div>
          </div>
          <div className="flex flex-col gap-2">
            <PasswordInput
              label={t('fields.createPassword')}
              placeholder={t('fields.createPasswordPlaceholder')}
              autoComplete="new-password"
              error={fieldError(t, errors.password)}
              {...register('password')}
            />
            <PasswordStrength value={password} />
          </div>
          <PasswordInput
            label={t('fields.confirmPassword')}
            placeholder={t('fields.confirmPasswordPlaceholder')}
            autoComplete="new-password"
            error={fieldError(t, errors.confirmPassword)}
            {...register('confirmPassword')}
          />
          <IconInput
            label={t('fields.referralCode')}
            icon={Gift}
            dir="ltr"
            placeholder={t('fields.referralPlaceholder')}
            autoComplete="off"
            className="h-full min-w-0 flex-1 bg-transparent text-[12px] text-ink uppercase placeholder:text-slate-400 placeholder:normal-case focus:outline-none"
            badge={<OptionalBadge label={t('fields.optional')} />}
            error={fieldError(t, errors.referralCode)}
            hint={appliedReferral ? <span className="text-emerald-600">{t('signup.referralApplied', { code: appliedReferral })}</span> : undefined}
            trailing={
              <button
                type="button"
                onClick={() => void applyReferral()}
                disabled={!referralCode.trim() || !!appliedReferral}
                className="focus-ring shrink-0 rounded-full bg-brand-50 px-2.5 py-1 text-[10px] font-semibold text-brand-600 hover:bg-brand-100 disabled:cursor-default disabled:opacity-60"
              >
                {appliedReferral ? t('signup.applied') : t('signup.apply')}
              </button>
            }
            {...register('referralCode', { onChange: () => setAppliedReferral(null) })}
          />
        </div>
        <SubmitButton state={submitState} label={t('signup.submit')} loadingLabel={t('signup.submitting')} successLabel={t('signup.created')} />
      </form>
      <SignupStatusDialog status={status} onContinue={goToDashboard} />
    </AuthLayout>
  )
}
