// What the shell shows: settings sections and core links, each with the permission(s) that unlock it.
// Module links come from the company's active modules (see AppShell).
import {
  BarChart3,
  Boxes,
  Building2,
  CreditCard,
  Hash,
  LayoutGrid,
  MapPin,
  Package,
  Percent,
  Receipt,
  ReceiptText,
  Settings,
  ShieldCheck,
  ShoppingBag,
  Truck,
  Users,
  UsersRound,
  Wallet,
  type LucideIcon,
} from 'lucide-react'
import { hasPermission, type Session } from '@/shared/api/session'

export type NavItem = { key: string; to: string; Icon: LucideIcon; anyOf: string[] }

export const settingsSections: NavItem[] = [
  { key: 'company', to: '/settings/company', Icon: Building2, anyOf: ['settings.company.manage'] },
  { key: 'tax', to: '/settings/tax', Icon: Percent, anyOf: ['settings.company.manage'] },
  { key: 'receipt', to: '/settings/receipt', Icon: ReceiptText, anyOf: ['settings.company.manage'] },
  { key: 'numbering', to: '/settings/numbering', Icon: Hash, anyOf: ['settings.company.manage'] },
  { key: 'payments', to: '/settings/payments', Icon: Wallet, anyOf: ['settings.company.manage'] },
  { key: 'branches', to: '/settings/branches', Icon: MapPin, anyOf: ['branches.manage'] },
  { key: 'staff', to: '/settings/staff', Icon: UsersRound, anyOf: ['users.manage'] },
  { key: 'roles', to: '/settings/roles', Icon: ShieldCheck, anyOf: ['roles.manage'] },
  { key: 'modules', to: '/settings/modules', Icon: LayoutGrid, anyOf: ['modules.manage'] },
  { key: 'subscription', to: '/settings/subscription', Icon: CreditCard, anyOf: ['billing.manage'] },
]

/** Core pages (customers since Phase 3; reports arrive in a later phase). */
export const coreLinks: NavItem[] = [
  { key: 'customers', to: '/customers', Icon: Users, anyOf: ['customers.view'] },
  { key: 'reports', to: '/reports', Icon: BarChart3, anyOf: ['reports.view', 'reports.view_own'] },
]

/** Sections of an application, shown under its sidebar entry while the user is inside it (key → shell.nav.<key>). */
export const appSections: Record<string, NavItem[]> = {
  'inventory-accounts': [
    { key: 'sales', to: '/inventory/sales', Icon: Receipt, anyOf: ['sales.invoices.manage'] },
    { key: 'items', to: '/inventory/items', Icon: Package, anyOf: ['inventory.items.view'] },
    { key: 'suppliers', to: '/inventory/suppliers', Icon: Truck, anyOf: ['inventory.purchases.manage'] },
    { key: 'purchases', to: '/inventory/purchases', Icon: ShoppingBag, anyOf: ['inventory.purchases.manage'] },
    { key: 'stock', to: '/inventory/stock', Icon: Boxes, anyOf: ['inventory.stock.transfer', 'inventory.stock.adjust', 'inventory.reports.view'] },
    { key: 'inventoryReports', to: '/inventory/reports', Icon: BarChart3, anyOf: ['inventory.reports.view'] },
  ],
}

export const settingsLink: NavItem = {
  key: 'settings',
  to: '/settings',
  Icon: Settings,
  anyOf: settingsSections.flatMap((s) => s.anyOf),
}

export const canSee = (session: Session | null, item: Pick<NavItem, 'anyOf'>) => item.anyOf.some((p) => hasPermission(session, p))
