// Route guards: signed in, signed out, company selected, module active, permission present.
import { Clock, Lock, PackageX } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, Navigate, Outlet, useLocation } from 'react-router'
import { useCompanyModules } from '@/core/dashboard/hooks/useDashboard'
import { hasPermission, useSession } from '@/shared/api/session'
import { EmptyState, FullPageLoader } from '@/shared/ui/Layout'

/** Signed-in users only; others go to /login and come back afterwards. */
export function RequireAuth() {
  const session = useSession()
  const location = useLocation()
  if (!session) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  return <Outlet />
}

/**
 * Login/sign-up pages: a user who arrives already signed in goes to the launcher instead.
 * A sign-in that happens on the page is left to the page, which knows where to go next
 * (the "Account Created" dialog after sign-up, the original page after login); redirecting here would unmount
 * it before its navigate runs.
 */
export function GuestOnly() {
  const session = useSession()
  const [signedInOnArrival] = useState(() => session !== null)
  return session && signedInOnArrival ? <Navigate to="/" replace /> : <Outlet />
}

/** Pages inside a company need a company token; without one the launcher lets the user pick a company. */
export function RequireCompany() {
  return useSession()?.companyId ? <Outlet /> : <Navigate to="/" replace />
}

function Blocked({ kind }: { kind: 'module' | 'comingSoon' | 'permission' }) {
  const { t } = useTranslation('common')
  const key = kind === 'permission' ? 'permission' : kind === 'comingSoon' ? 'comingSoon' : 'module'
  return (
    <div className="mx-auto max-w-lg py-10">
      <EmptyState
        icon={kind === 'permission' ? Lock : kind === 'comingSoon' ? Clock : PackageX}
        title={t(`guards.${key}Title`)}
        body={t(`guards.${key}Body`)}
        action={
          <Link to="/" className="focus-ring rounded text-[13px] font-medium text-brand-600 hover:text-brand-700">
            {t('guards.backToLauncher')}
          </Link>
        }
      />
    </div>
  )
}

/** The module's screens only while the module is active for the company. */
export function RequireModule({ moduleKey }: { moduleKey: string }) {
  const { t } = useTranslation('common')
  const modules = useCompanyModules()
  if (modules.isPending) return <FullPageLoader label={t('loading')} />
  const app = modules.data?.find((m) => m.key === moduleKey)
  if (app?.status === 'Active') return <Outlet />
  return <Blocked kind={app?.isComingSoon ? 'comingSoon' : 'module'} />
}

/** Any one of the permissions unlocks the page (Owner's "*" unlocks all). */
export function RequirePermission({ anyOf, children }: { anyOf: string[]; children?: ReactNode }) {
  const session = useSession()
  if (!anyOf.some((p) => hasPermission(session, p))) return <Blocked kind="permission" />
  return children ?? <Outlet />
}
