// POS quick user switch (spec 4.4): on a device already signed in to a branch, a staff member picks their
// name and enters their 4-digit PIN. Touch-first (56px keys) and keyboard-friendly (digits, Backspace, Escape).
import { ArrowLeft, Delete, Lock, UserRound } from 'lucide-react'
import { useCallback, useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { appPath } from '@/core/dashboard/components/appVisuals'
import { useCompanyModules, useCurrentCompany } from '@/core/dashboard/hooks/useDashboard'
import { useBranches } from '@/core/settings/api'
import { isApiError } from '@/shared/api/client'
import { useSession } from '@/shared/api/session'
import { errorMessage } from '@/shared/forms'
import { EmptyState, LanguageSwitch, Skeleton, Spinner } from '@/shared/ui'
import { usePinLogin, usePinUsers, type PinUser } from './api'

const PIN_LENGTH = 4
const KEYS = ['1', '2', '3', '4', '5', '6', '7', '8', '9'] as const

export default function PinSwitchPage() {
  const { t } = useTranslation('auth')
  const navigate = useNavigate()
  const session = useSession()
  const company = useCurrentCompany()
  const branches = useBranches()
  const modules = useCompanyModules()
  const users = usePinUsers()
  const pinLogin = usePinLogin()
  const [user, setUser] = useState<PinUser | null>(null)
  const [pin, setPin] = useState('')

  const branch = branches.data?.find((b) => b.id === session?.branchId)
  const firstApp = modules.data?.find((m) => m.status === 'Active')

  const submit = useCallback(
    (value: string) => {
      if (!user) return
      pinLogin.mutate(
        { userId: user.userId, pin: value },
        {
          onSuccess: () => navigate(firstApp ? appPath(firstApp.key) : '/', { replace: true }),
          onError: () => setPin(''),
        },
      )
    },
    [user, pinLogin, navigate, firstApp],
  )

  const press = useCallback(
    (digit: string) => {
      if (pinLogin.isPending || pin.length >= PIN_LENGTH) return
      if (pinLogin.isError) pinLogin.reset()
      const next = pin + digit
      setPin(next)
      if (next.length === PIN_LENGTH) submit(next)
    },
    [pin, pinLogin, submit],
  )

  const back = useCallback(() => {
    setUser(null)
    setPin('')
    pinLogin.reset()
  }, [pinLogin])

  useEffect(() => {
    if (!user) return
    const onKey = (e: KeyboardEvent) => {
      if (/^\d$/.test(e.key)) press(e.key)
      else if (e.key === 'Backspace') setPin((p) => p.slice(0, -1))
      else if (e.key === 'Escape') back()
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [user, press, back])

  const locked = isApiError(pinLogin.error) && pinLogin.error.code === 'auth.pin_locked'

  return (
    <div className="flex min-h-full flex-col bg-page">
      <header className="flex h-14 items-center justify-between gap-3 border-b border-line bg-white px-4 sm:px-6">
        <Link to="/" className="focus-ring inline-flex min-h-11 items-center gap-1.5 rounded-lg text-[13px] font-medium text-brand-600 hover:text-brand-700">
          <ArrowLeft size={16} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
          {t('pin.exit')}
        </Link>
        <p className="min-w-0 truncate text-center text-[13px] text-muted">
          <span className="font-medium text-ink">{company.data?.name}</span>
          {branch && ` · ${branch.name}`}
        </p>
        <LanguageSwitch compact />
      </header>

      <main className="flex flex-1 justify-center px-4 py-8">
        {!user ? (
          <section aria-labelledby="pin-users" className="w-full max-w-3xl">
            <h1 id="pin-users" className="text-center text-lg font-bold text-ink">
              {t('pin.whoTitle')}
            </h1>
            <p className="mt-1 text-center text-[13px] text-muted">{t('pin.whoSubtitle')}</p>
            <div className="mt-6 grid grid-cols-2 gap-3 sm:grid-cols-3 md:grid-cols-4">
              {users.isPending &&
                Array.from({ length: 4 }, (_, i) => <Skeleton key={i} className="h-28 rounded-xl" />)}
              {users.data?.map((u) => (
                <button
                  key={u.userId}
                  type="button"
                  onClick={() => setUser(u)}
                  className="focus-ring flex min-h-28 flex-col items-center justify-center gap-2 rounded-xl border border-line bg-white p-3 text-center transition-colors hover:border-brand-300 hover:bg-brand-50/40"
                >
                  <span aria-hidden="true" className="flex size-10 items-center justify-center rounded-full bg-brand-100 text-[13px] font-semibold text-brand-700">
                    {initials(u.fullName)}
                  </span>
                  <span className="text-[13px] font-semibold text-ink">{u.fullName}</span>
                  <span className="flex items-center gap-1 text-[11px] text-muted">
                    {u.locked && <Lock size={11} strokeWidth={2} aria-hidden="true" className="text-amber-600" />}
                    {u.locked ? t('pin.locked') : t(`roles.${u.role}`, { ns: 'dashboard', defaultValue: u.role })}
                  </span>
                </button>
              ))}
            </div>
            {users.isSuccess && users.data.length === 0 && (
              <div className="mt-6">
                <EmptyState icon={UserRound} title={t('pin.noUsersTitle')} body={t('pin.noUsersBody')} />
              </div>
            )}
            {users.isError && (
              <p role="alert" className="mt-6 text-center text-[13px] text-red-600">
                {errorMessage(t, users.error)}
              </p>
            )}
          </section>
        ) : (
          <section aria-labelledby="pin-entry" className="flex w-full max-w-xs flex-col items-center">
            <button type="button" onClick={back} className="focus-ring inline-flex min-h-11 items-center gap-1.5 self-start rounded-lg text-[13px] font-medium text-brand-600 hover:text-brand-700">
              <ArrowLeft size={16} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
              {t('pin.otherUser')}
            </button>
            <h1 id="pin-entry" className="mt-4 text-lg font-bold text-ink">
              {t('pin.enterTitle', { name: user.fullName })}
            </h1>

            <div className="mt-5 flex gap-3" role="img" aria-label={t('pin.progress', { entered: pin.length, total: PIN_LENGTH })}>
              {Array.from({ length: PIN_LENGTH }, (_, i) => (
                <span key={i} className={`size-3.5 rounded-full border-2 ${i < pin.length ? 'border-brand-600 bg-brand-600' : 'border-gray-300'}`} />
              ))}
            </div>

            <p role="alert" className="mt-3 min-h-5 text-center text-xs text-red-600">
              {pinLogin.isError && (locked ? t('pin.lockedMessage') : errorMessage(t, pinLogin.error))}
            </p>

            <div className="mt-2 grid w-full grid-cols-3 gap-3">
              {KEYS.map((k) => (
                <Key key={k} label={k} onPress={() => press(k)} disabled={pinLogin.isPending || locked} />
              ))}
              <span />
              <Key label="0" onPress={() => press('0')} disabled={pinLogin.isPending || locked} />
              <button
                type="button"
                aria-label={t('pin.delete')}
                onClick={() => setPin((p) => p.slice(0, -1))}
                disabled={pinLogin.isPending || pin.length === 0}
                className="focus-ring flex h-14 items-center justify-center rounded-xl text-muted transition-colors hover:bg-gray-100 disabled:opacity-40"
              >
                <Delete size={20} strokeWidth={1.75} className="rtl:-scale-x-100" />
              </button>
            </div>
            {pinLogin.isPending && <Spinner label={t('pin.checking')} className="mt-4 text-muted" />}
          </section>
        )}
      </main>
    </div>
  )
}

function Key({ label, onPress, disabled }: { label: string; onPress: () => void; disabled?: boolean }) {
  return (
    <button
      type="button"
      onClick={onPress}
      disabled={disabled}
      className="focus-ring h-14 rounded-xl border border-line bg-white text-xl font-semibold text-ink transition-colors hover:bg-gray-50 active:bg-gray-100 disabled:opacity-40"
    >
      {label}
    </button>
  )
}

const initials = (name: string) =>
  name
    .split(/\s+/)
    .map((p) => p[0])
    .slice(0, 2)
    .join('')
    .toUpperCase()
