// Route table. Public: login, sign-up, forgot password. Signed in: the launcher (companies are created there). Inside a company:
// the app shell (modules, settings), the POS screens and the PIN switch. Pages are code-split.
import { createBrowserRouter, type RouteObject } from 'react-router'
import { GuestOnly, RequireAuth, RequireCompany, RequireModule, RequirePermission } from '@/app/guards'
import { coreLinks, settingsSections } from '@/app/navigation'
import { zohoCrmRoutes } from '@/integrations/zoho-crm/routes'
import { laundryRoutes } from '@/modules/laundry/routes'
import { restaurantPosRoutes, restaurantRoutes } from '@/modules/restaurant/routes'
import { inventoryAccountsRoutes } from '@/modules/inventory-accounts/routes'
import { retailPosRoutes } from '@/modules/retail-pos/routes'

type PageModule = { default: React.ComponentType }

/** Turns a dynamic import of a page (default export) into a lazy route. */
const page = (load: () => Promise<PageModule>): Pick<RouteObject, 'lazy'> => ({
  lazy: async () => ({ Component: (await load()).default }),
})

const permissionOf = (key: string, list = settingsSections) => list.find((s) => s.key === key)!.anyOf

/** A settings section behind its permission. */
const section = (key: string, load: () => Promise<PageModule>): RouteObject => ({
  path: key,
  element: <RequirePermission anyOf={permissionOf(key)} />,
  children: [{ index: true, ...page(load) }],
})

/** Module routes only while the module is active for the company. */
const moduleRoutes = (moduleKey: string, routes: RouteObject[]): RouteObject => ({
  element: <RequireModule moduleKey={moduleKey} />,
  children: routes,
})

export const router = createBrowserRouter([
  {
    Component: GuestOnly,
    children: [
      { path: '/login', ...page(() => import('@/core/auth/LoginPage')) },
      { path: '/signup', ...page(() => import('@/core/auth/SignupPage')) },
      { path: '/forgot-password', ...page(() => import('@/core/auth/ForgotPasswordPage')) },
    ],
  },
  {
    Component: RequireAuth,
    children: [
      { path: '/', ...page(() => import('@/core/dashboard/ApplicationLauncherPage')) },
      { path: '/apps/:key', ...page(() => import('@/core/apps/AppPlaceholderPage')) },
      {
        Component: RequireCompany,
        children: [
          { path: '/pin', ...page(() => import('@/core/auth/PinSwitchPage')) },
          {
            lazy: async () => ({ Component: (await import('@/app/layouts/AppShell')).AppShell }),
            children: [
              {
                path: 'customers',
                element: <RequirePermission anyOf={permissionOf('customers', coreLinks)} />,
                children: [
                  { index: true, ...page(() => import('@/core/customers')) },
                  { path: ':id', ...page(() => import('@/core/customers/CustomerDetailPage')) },
                ],
              },
              {
                path: 'reports',
                element: <RequirePermission anyOf={permissionOf('reports', coreLinks)} />,
                children: [{ index: true, ...page(() => import('@/core/reports')) }],
              },
              { path: 'orders', ...page(() => import('@/core/orders')) },
              { path: 'catalog', ...page(() => import('@/core/catalog')) },
              {
                path: 'settings',
                ...page(() => import('@/core/settings/SettingsLayout')),
                children: [
                  section('company', () => import('@/core/settings/pages/CompanyProfilePage')),
                  section('tax', () => import('@/core/settings/pages/TaxSettingsPage')),
                  section('receipt', () => import('@/core/settings/pages/ReceiptSettingsPage')),
                  section('numbering', () => import('@/core/settings/pages/NumberingPage')),
                  section('payments', () => import('@/core/settings/pages/PaymentMethodsPage')),
                  section('branches', () => import('@/core/settings/pages/BranchesPage')),
                  section('staff', () => import('@/core/settings/pages/StaffPage')),
                  section('roles', () => import('@/core/settings/pages/RolesPage')),
                  section('modules', () => import('@/core/settings/pages/ModulesPage')),
                  section('subscription', () => import('@/core/settings/pages/SubscriptionPage')),
                ],
              },
              moduleRoutes('laundry', laundryRoutes),
              moduleRoutes('inventory-accounts', inventoryAccountsRoutes),
              moduleRoutes('retail-pos', retailPosRoutes),
              moduleRoutes('restaurant', restaurantRoutes),
              moduleRoutes('crm', zohoCrmRoutes),
            ],
          },
          {
            path: '/pos',
            lazy: async () => ({ Component: (await import('@/app/layouts/PosLayout')).PosLayout }),
            children: [{ index: true, ...page(() => import('@/core/pos')) }, moduleRoutes('waiter', restaurantPosRoutes)],
          },
        ],
      },
    ],
  },
  { path: '*', ...page(() => import('@/core/apps/NotFoundPage')) },
])
