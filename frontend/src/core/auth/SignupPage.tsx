// Sign up (spec 4.1): name, email, phone, password, preferred language; then the onboarding wizard.
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { z } from 'zod'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { Button, FormError, SelectField, Spinner, TextField } from '@/shared/ui'
import { useSignup } from './api'
import { AuthLayout } from './AuthLayout'

export const MIN_PASSWORD_LENGTH = 8

const schema = z.object({
  fullName: z.string().trim().min(1, 'validation.required').max(200, 'validation.tooLong'),
  email: z.string().trim().min(1, 'validation.required').pipe(z.email('validation.email')),
  phone: z.string().trim().min(1, 'validation.required').max(32, 'validation.tooLong'),
  password: z.string().min(MIN_PASSWORD_LENGTH, 'validation.passwordTooShort'),
  preferredLanguage: z.enum(['en', 'ar']),
})

const FIELDS = ['fullName', 'email', 'phone', 'password', 'preferredLanguage'] as const

export default function SignupPage() {
  const { t, i18n } = useTranslation('auth')
  const navigate = useNavigate()
  const signup = useSignup()

  const { register, handleSubmit, formState, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { fullName: '', email: '', phone: '', password: '', preferredLanguage: (i18n.resolvedLanguage === 'ar' ? 'ar' : 'en') as 'ar' | 'en' },
  })
  const { errors } = formState

  const submit = handleSubmit((values) =>
    signup.mutate(values, {
      onSuccess: () => navigate('/onboarding', { replace: true }),
      onError: (error) => applyServerErrors(error, setError, FIELDS),
    }),
  )

  // Field errors from the server are shown on the fields; anything else (e.g. email taken) above the form.
  const formMessage = signup.isError && !Object.values(errors).some((e) => e?.type === 'server') ? errorMessage(t, signup.error) : null

  return (
    <AuthLayout
      title={t('signup.title')}
      subtitle={t('signup.subtitle')}
      footer={
        <>
          {t('signup.haveAccount')}{' '}
          <Link to="/login" className="focus-ring rounded font-medium text-brand-600 hover:text-brand-700">
            {t('signup.signIn')}
          </Link>
        </>
      }
    >
      <form onSubmit={submit} noValidate className="space-y-4">
        <FormError message={formMessage} />
        <TextField label={t('fields.fullName')} autoComplete="name" autoFocus error={fieldError(t, errors.fullName)} {...register('fullName')} />
        <TextField label={t('fields.email')} type="email" autoComplete="email" dir="ltr" error={fieldError(t, errors.email)} {...register('email')} />
        <TextField label={t('fields.phone')} type="tel" autoComplete="tel" dir="ltr" error={fieldError(t, errors.phone)} {...register('phone')} />
        <TextField
          label={t('fields.password')}
          type="password"
          autoComplete="new-password"
          hint={t('signup.passwordHint', { min: MIN_PASSWORD_LENGTH })}
          error={fieldError(t, errors.password)}
          {...register('password')}
        />
        <SelectField label={t('fields.language')} error={fieldError(t, errors.preferredLanguage)} {...register('preferredLanguage')}>
          <option value="en">English</option>
          <option value="ar">العربية</option>
        </SelectField>
        <Button type="submit" className="w-full" disabled={signup.isPending}>
          {signup.isPending && <Spinner />}
          {t('signup.submit')}
        </Button>
      </form>
    </AuthLayout>
  )
}
