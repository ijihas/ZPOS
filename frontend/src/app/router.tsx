// Route table: core pages and every module's pages are code-split and loaded on first visit.
import { createBrowserRouter, type RouteObject } from 'react-router'
import { AdminLayout } from '@/app/layouts/AdminLayout'
import { PosLayout } from '@/app/layouts/PosLayout'
import { zohoCrmRoutes } from '@/integrations/zoho-crm/routes'
import { laundryRoutes } from '@/modules/laundry/routes'
import { restaurantPosRoutes, restaurantRoutes } from '@/modules/restaurant/routes'
import { supermarketRoutes } from '@/modules/supermarket/routes'

type PageModule = { default: React.ComponentType }

/** Turns a dynamic import of a page (default export) into a lazy route. */
const page = (load: () => Promise<PageModule>): Pick<RouteObject, 'lazy'> => ({
  lazy: async () => ({ Component: (await load()).default }),
})

export const router = createBrowserRouter([
  { path: '/login', ...page(() => import('@/core/auth')) },
  // Application Launcher (full-width, own top bar) and per-app placeholder pages.
  { path: '/', ...page(() => import('@/core/dashboard/ApplicationLauncherPage')) },
  { path: '/apps/van-sales', ...page(() => import('@/core/apps/VanSalesDashboardPage')) },
  { path: '/apps/:key', ...page(() => import('@/core/apps/AppPlaceholderPage')) },
  {
    // Back-office pages share the sidebar layout (pathless layout route).
    Component: AdminLayout,
    children: [
      { path: 'catalog', ...page(() => import('@/core/catalog')) },
      { path: 'accounts', ...page(() => import('@/core/accounts')) },
      { path: 'sales/invoices', ...page(() => import('@/core/sales/SalesInvoiceListPage')) },
      { path: 'sales/invoices/new', ...page(() => import('@/core/sales/SalesInvoicePage')) },
      { path: 'purchases/invoices', ...page(() => import('@/core/purchases/PurchaseInvoiceListPage')) },
      { path: 'purchases/invoices/new', ...page(() => import('@/core/purchases/PurchaseInvoicePage')) },
      { path: 'customers', ...page(() => import('@/core/customers')) },
      { path: 'orders', ...page(() => import('@/core/orders')) },
      { path: 'reports', ...page(() => import('@/core/reports')) },
      { path: 'reports/sales', ...page(() => import('@/core/reports/SalesReportPage')) },
      { path: 'tools/barcode-designer', ...page(() => import('@/core/tools/BarcodeDesignerPage')) },
      { path: 'tools/invoice-settings', ...page(() => import('@/core/tools/InvoiceSettingsPage')) },
      { path: 'settings', ...page(() => import('@/core/settings')) },
      ...laundryRoutes,
      ...supermarketRoutes,
      ...restaurantRoutes,
      ...zohoCrmRoutes,
    ],
  },
  {
    path: '/pos',
    Component: PosLayout,
    children: [{ index: true, ...page(() => import('@/core/pos')) }, ...restaurantPosRoutes],
  },
])
