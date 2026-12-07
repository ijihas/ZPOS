// Sign in with email (or staff username) and password; returns to the page the user wanted, else the launcher.
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Link, useLocation, useNavigate } from 'react-router'
import { z } from 'zod'
import { errorMessage, fieldError } from '@/shared/forms'
import { Button, FormError, Spinner, TextField } from '@/shared/ui'
import { useLogin } from './api'
import { AuthLayout } from './AuthLayout'

const schema = z.object({
  login: z.string().trim().min(1, 'validation.required'),
  password: z.string().min(1, 'validation.required'),
})

export default function LoginPage() {
  const { t } = useTranslation('auth')
  const navigate = useNavigate()
  const location = useLocation()
  const login = useLogin()
  const from = (location.state as { from?: string } | null)?.from ?? '/'

  const { register, handleSubmit, formState } = useForm({ resolver: zodResolver(schema), defaultValues: { login: '', password: '' } })
  const { errors } = formState

  const submit = handleSubmit((values) => login.mutate(values, { onSuccess: () => navigate(from, { replace: true }) }))

  return (
    <AuthLayout
      title={t('login.title')}
      subtitle={t('login.subtitle')}
      footer={
        <>
          {t('login.noAccount')}{' '}
          <Link to="/signup" className="focus-ring rounded font-medium text-brand-600 hover:text-brand-700">
            {t('login.signUp')}
          </Link>
        </>
      }
    >
      <form onSubmit={submit} noValidate className="space-y-4">
        <FormError message={login.isError ? errorMessage(t, login.error) : null} />
        <TextField label={t('fields.login')} autoComplete="username" autoFocus error={fieldError(t, errors.login)} {...register('login')} />
        <div>
          <TextField label={t('fields.password')} type="password" autoComplete="current-password" error={fieldError(t, errors.password)} {...register('password')} />
          <Link to="/forgot-password" className="focus-ring mt-1.5 inline-block rounded text-xs font-medium text-brand-600 hover:text-brand-700">
            {t('login.forgot')}
          </Link>
        </div>
        <Button type="submit" className="w-full" disabled={login.isPending}>
          {login.isPending && <Spinner />}
          {t('login.submit')}
        </Button>
      </form>
    </AuthLayout>
  )
}
