// Full-screen, touch-friendly shell for the till, waiter and kitchen screens: back office link,
// online/offline state and the PIN user switch.
import { ArrowLeft, Monitor } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link, Outlet } from 'react-router'
import { useOnlineStatus } from '@/shared/hooks/useOnlineStatus'

export function PosLayout() {
  const { t } = useTranslation()
  const online = useOnlineStatus()

  return (
    <div className="flex h-full flex-col bg-white">
      <header className="flex h-14 items-center justify-between gap-3 border-b border-line px-4">
        <Link to="/" className="focus-ring inline-flex min-h-11 items-center gap-1.5 rounded-lg text-[13px] font-medium text-brand-600 hover:text-brand-700">
          <ArrowLeft size={16} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
          {t('shell.backOffice')}
        </Link>
        <div className="flex items-center gap-3">
          <span role="status" className={`text-xs font-medium ${online ? 'text-emerald-600' : 'text-amber-600'}`}>
            {online ? t('shell.online') : t('shell.offline')}
          </span>
          <Link
            to="/pin"
            className="focus-ring inline-flex min-h-11 items-center gap-1.5 rounded-lg border border-line px-3 text-[13px] font-medium text-ink hover:bg-gray-50"
          >
            <Monitor size={16} strokeWidth={1.75} aria-hidden="true" />
            {t('shell.switchUser')}
          </Link>
        </div>
      </header>
      <main className="flex-1 overflow-auto p-4">
        <Outlet />
      </main>
    </div>
  )
}
