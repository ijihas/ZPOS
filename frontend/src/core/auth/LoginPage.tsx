// Sign in with email (or staff username) and password, in the account card style. "Remember me" keeps the session
// across browser restarts (persistent refresh cookie); without it the session ends with the browser.
// Returns to the page the user wanted, else the launcher.
import { zodResolver } from '@hookform/resolvers/zod'
import { UserRound } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Link, useLocation, useNavigate } from 'react-router'
import { z } from 'zod'
import { errorMessage, fieldError } from '@/shared/forms'
import { Checkbox, FormError } from '@/shared/ui'
import { useLogin } from './api'
import { AuthLayout } from './AuthLayout'
import { IconInput, PasswordInput, SubmitButton } from './components/AccountFields'

const schema = z.object({
  login: z.string().trim().min(1, 'validation.required'),
  password: z.string().min(1, 'validation.required'),
  rememberMe: z.boolean(),
})

export default function LoginPage() {
  const { t } = useTranslation('auth')
  const navigate = useNavigate()
  const location = useLocation()
  const login = useLogin()
  const from = (location.state as { from?: string } | null)?.from ?? '/'

  const { register, handleSubmit, formState } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { login: '', password: '', rememberMe: true },
  })
  const { errors } = formState

  const submit = handleSubmit((values) => login.mutate(values, { onSuccess: () => void navigate(from, { replace: true }) }))

  return (
    <AuthLayout
      title={t('login.title')}
      subtitle={t('login.subtitle')}
      footer={
        <>
          {t('login.noAccount')}{' '}
          <Link to="/signup" className="focus-ring rounded font-semibold text-brand-600 hover:text-brand-700">
            {t('login.signUp')}
          </Link>
        </>
      }
    >
      <form onSubmit={submit} noValidate className="flex flex-col gap-4">
        <FormError message={login.isError ? errorMessage(t, login.error) : null} />
        <div className="flex flex-col gap-3">
          <IconInput
            label={t('fields.login')}
            icon={UserRound}
            dir="ltr"
            placeholder={t('fields.loginPlaceholder')}
            autoComplete="username"
            autoFocus
            error={fieldError(t, errors.login)}
            {...register('login')}
          />
          <PasswordInput
            label={t('fields.password')}
            placeholder={t('fields.passwordPlaceholder')}
            autoComplete="current-password"
            error={fieldError(t, errors.password)}
            {...register('password')}
          />
          <div className="flex items-center justify-between gap-3">
            <Checkbox label={<span className="text-xs text-slate-600">{t('fields.rememberMe')}</span>} className="items-center" {...register('rememberMe')} />
            <Link to="/forgot-password" className="focus-ring rounded text-xs font-medium text-brand-600 hover:text-brand-700">
              {t('login.forgot')}
            </Link>
          </div>
        </div>
        <SubmitButton state={login.isPending ? 'loading' : 'idle'} label={t('login.submit')} loadingLabel={t('login.submitting')} />
      </form>
    </AuthLayout>
  )
}
