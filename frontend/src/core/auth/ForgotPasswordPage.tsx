// Forgot password: asks for the email and always confirms the same way (the API does not reveal accounts).
// The reset email itself is not sent yet: the API is a stub until the mail service exists.
import { zodResolver } from '@hookform/resolvers/zod'
import { MailCheck } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { z } from 'zod'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { Button, FormError, Spinner, TextField } from '@/shared/ui'
import { useForgotPassword } from './api'
import { AuthLayout } from './AuthLayout'

const schema = z.object({ email: z.string().trim().min(1, 'validation.required').pipe(z.email('validation.email')) })

export default function ForgotPasswordPage() {
  const { t } = useTranslation('auth')
  const request = useForgotPassword()
  const { register, handleSubmit, formState, setError, getValues } = useForm({ resolver: zodResolver(schema), defaultValues: { email: '' } })

  const submit = handleSubmit(({ email }) => request.mutate(email, { onError: (error) => applyServerErrors(error, setError, ['email']) }))
  const backLink = (
    <Link to="/login" className="focus-ring rounded font-medium text-brand-600 hover:text-brand-700">
      {t('forgot.back')}
    </Link>
  )

  if (request.isSuccess) {
    return (
      <AuthLayout title={t('forgot.sentTitle')} footer={backLink}>
        <div className="flex flex-col items-center text-center">
          <span aria-hidden="true" className="flex size-11 items-center justify-center rounded-[10px] bg-emerald-50 text-emerald-600">
            <MailCheck size={20} strokeWidth={1.75} />
          </span>
          <p role="status" className="mt-3 text-[13px] text-muted">
            {t('forgot.sentBody', { email: getValues('email') })}
          </p>
        </div>
      </AuthLayout>
    )
  }

  return (
    <AuthLayout title={t('forgot.title')} subtitle={t('forgot.subtitle')} footer={backLink}>
      <form onSubmit={submit} noValidate className="space-y-4">
        <FormError message={request.isError && !formState.errors.email ? errorMessage(t, request.error) : null} />
        <TextField label={t('fields.email')} type="email" autoComplete="email" dir="ltr" autoFocus error={fieldError(t, formState.errors.email)} {...register('email')} />
        <Button type="submit" className="w-full" disabled={request.isPending}>
          {request.isPending && <Spinner />}
          {t('forgot.submit')}
        </Button>
      </form>
    </AuthLayout>
  )
}
