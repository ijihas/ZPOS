// What the shell shows: settings sections and core links, each with the permission(s) that unlock it.
// Module links come from the company's active modules (see AppShell).
import { BarChart3, Building2, CreditCard, LayoutGrid, MapPin, Settings, ShieldCheck, Users, UsersRound, type LucideIcon } from 'lucide-react'
import { hasPermission, type Session } from '@/shared/api/session'

export type NavItem = { key: string; to: string; Icon: LucideIcon; anyOf: string[] }

export const settingsSections: NavItem[] = [
  { key: 'company', to: '/settings/company', Icon: Building2, anyOf: ['settings.company.manage'] },
  { key: 'branches', to: '/settings/branches', Icon: MapPin, anyOf: ['branches.manage'] },
  { key: 'staff', to: '/settings/staff', Icon: UsersRound, anyOf: ['users.manage'] },
  { key: 'roles', to: '/settings/roles', Icon: ShieldCheck, anyOf: ['roles.manage'] },
  { key: 'modules', to: '/settings/modules', Icon: LayoutGrid, anyOf: ['modules.manage'] },
  { key: 'subscription', to: '/settings/subscription', Icon: CreditCard, anyOf: ['billing.manage'] },
]

/** Core pages; their screens arrive in later phases (customers: 3, reports: 7). */
export const coreLinks: NavItem[] = [
  { key: 'customers', to: '/customers', Icon: Users, anyOf: ['customers.view'] },
  { key: 'reports', to: '/reports', Icon: BarChart3, anyOf: ['reports.view', 'reports.view_own'] },
]

export const settingsLink: NavItem = {
  key: 'settings',
  to: '/settings',
  Icon: Settings,
  anyOf: settingsSections.flatMap((s) => s.anyOf),
}

export const canSee = (session: Session | null, item: Pick<NavItem, 'anyOf'>) => item.anyOf.some((p) => hasPermission(session, p))
