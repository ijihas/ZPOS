// Settings area: section navigation (only the sections the user's permissions allow) and the section page.
import { useTranslation } from 'react-i18next'
import { Navigate, NavLink, Outlet, useLocation } from 'react-router'
import { canSee, settingsSections } from '@/app/navigation'
import { useSession } from '@/shared/api/session'

const tabClass = ({ isActive }: { isActive: boolean }) =>
  `focus-ring flex h-9 shrink-0 items-center gap-2 rounded-lg px-3 text-[13px] font-medium whitespace-nowrap transition-colors ${
    isActive ? 'bg-white text-ink shadow-sm ring-1 ring-line' : 'text-muted hover:text-ink'
  }`

export default function SettingsLayout() {
  const { t } = useTranslation('settings')
  const session = useSession()
  const location = useLocation()
  const sections = settingsSections.filter((s) => canSee(session, s))

  // /settings → the first section this user may open.
  if (location.pathname.replace(/\/$/, '') === '/settings' && sections[0]) return <Navigate to={sections[0].to} replace />

  return (
    <div>
      <h1 className="text-lg font-bold text-ink">{t('title')}</h1>
      <nav aria-label={t('sections')} className="mt-3 mb-6 flex gap-1 overflow-x-auto rounded-xl bg-gray-100/80 p-1 [scrollbar-width:none] lg:flex-wrap lg:overflow-visible">
        {sections.map(({ key, to, Icon }) => (
          <NavLink key={key} to={to} className={tabClass}>
            <Icon size={15} strokeWidth={1.75} aria-hidden="true" />
            {t(`nav.${key}`)}
          </NavLink>
        ))}
      </nav>
      <Outlet />
    </div>
  )
}
