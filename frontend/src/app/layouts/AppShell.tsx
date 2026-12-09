// Shell inside a company: top bar (company + branch switcher, notifications, language, user menu) and a
// sidebar built from the company's active modules and the user's permissions.
import { Monitor } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { NavLink, Outlet, useLocation } from 'react-router'
import { appSections, canSee, coreLinks, settingsLink, type NavItem } from '@/app/navigation'
import { BranchSwitcher, CompanySwitcher } from '@/app/shell/ContextSwitcher'
import { useShellUser } from '@/app/shell/useShellUser'
import { appPath, appVisual } from '@/core/dashboard/components/appVisuals'
import { useCompanyModules, useCurrentCompany } from '@/core/dashboard/hooks/useDashboard'
import { useSession } from '@/shared/api/session'
import { Skeleton, TopBar } from '@/shared/ui'

const linkClass = ({ isActive }: { isActive: boolean }) =>
  `focus-ring flex h-9 shrink-0 items-center gap-2.5 rounded-lg px-3 text-[13px] font-medium whitespace-nowrap transition-colors ${
    isActive ? 'bg-brand-50 text-brand-700' : 'text-muted hover:bg-gray-100 hover:text-ink'
  }`

function SectionLabel({ children }: { children: string }) {
  return <p className="mt-5 mb-1.5 hidden px-3 text-[11px] font-semibold tracking-wide text-muted uppercase lg:block">{children}</p>
}

export function AppShell() {
  const { t } = useTranslation()
  const session = useSession()
  const user = useShellUser()
  const company = useCurrentCompany()
  const modules = useCompanyModules()
  const location = useLocation()

  const activeApps = (modules.data ?? []).filter((m) => m.status === 'Active')
  const links = coreLinks.filter((item) => canSee(session, item))
  const showSettings = canSee(session, settingsLink)

  const renderLink = (item: NavItem) => (
    <NavLink key={item.key} to={item.to} className={linkClass}>
      <item.Icon size={16} strokeWidth={1.75} aria-hidden="true" />
      {t(`shell.nav.${item.key}`)}
    </NavLink>
  )

  return (
    <div className="flex min-h-full flex-col bg-page">
      <TopBar
        user={user}
        current={company.data?.name ?? '…'}
        context={
          <>
            <CompanySwitcher />
            <BranchSwitcher />
          </>
        }
      />

      <div className="flex min-h-0 flex-1 flex-col lg:flex-row">
        <aside className="shrink-0 border-b border-line bg-white lg:w-56 lg:border-e lg:border-b-0 print:hidden">
          <nav aria-label={t('shell.navigation')} className="flex gap-1 overflow-x-auto p-2 lg:sticky lg:top-14 lg:flex-col lg:overflow-visible lg:p-3">
            <SectionLabel>{t('shell.applications')}</SectionLabel>
            {modules.isPending
              ? [0, 1].map((i) => <Skeleton key={i} className="h-9 w-32 shrink-0 rounded-lg lg:w-full" />)
              : activeApps.map((app) => {
                  const { Icon } = appVisual(app.key)
                  const root = appPath(app.key)
                  // Inside an app with sections (Inventory & Accounts): its sections follow, indented.
                  const sections = location.pathname.startsWith(root) ? (appSections[app.key] ?? []).filter((s) => canSee(session, s)) : []
                  return (
                    <div key={app.key} className="contents">
                      <NavLink to={root} end={sections.length > 0} className={linkClass}>
                        <Icon size={16} strokeWidth={1.75} aria-hidden="true" />
                        {t(`apps.${app.key}.name`)}
                      </NavLink>
                      {sections.map((s) => (
                        <NavLink key={s.key} to={s.to} className={(state) => `${linkClass(state)} lg:ms-4`}>
                          <s.Icon size={15} strokeWidth={1.75} aria-hidden="true" />
                          {t(`shell.nav.${s.key}`)}
                        </NavLink>
                      ))}
                    </div>
                  )
                })}

            {links.length > 0 && <SectionLabel>{t('shell.business')}</SectionLabel>}
            {links.map(renderLink)}

            {showSettings && (
              <>
                <SectionLabel>{t('shell.administration')}</SectionLabel>
                {renderLink(settingsLink)}
              </>
            )}

            {session?.branchId && (
              <NavLink
                to="/pin"
                className="focus-ring flex h-9 shrink-0 items-center gap-2.5 rounded-lg border border-line px-3 text-[13px] font-medium whitespace-nowrap text-ink hover:bg-gray-50 lg:mt-6"
              >
                <Monitor size={16} strokeWidth={1.75} aria-hidden="true" />
                {t('shell.switchUser')}
              </NavLink>
            )}
          </nav>
        </aside>

        <main className="min-w-0 flex-1 px-4 py-6 sm:px-6 print:p-0">
          <div className="mx-auto max-w-[1180px]">
            <Outlet />
          </div>
        </main>
      </div>
    </div>
  )
}
