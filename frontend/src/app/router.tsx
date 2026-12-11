// Route table: core pages and every module's pages are code-split and loaded on first visit.
import { createBrowserRouter, type RouteObject } from 'react-router'
import { AdminLayout } from '@/app/layouts/AdminLayout'
import { PosLayout } from '@/app/layouts/PosLayout'
import { AppShell } from '@/app/AppShell'
import { GuestOnly, RequireAuth, RequireCompany } from '@/app/guards'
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
  {
    Component: AppShell,
    children: [
      {
        Component: GuestOnly,
        children: [
          { path: 'login', ...page(() => import('@/core/auth/LoginPage')) },
          { path: 'signup', ...page(() => import('@/core/auth/SignupPage')) },
          { path: 'forgot-password', ...page(() => import('@/core/auth/ForgotPasswordPage')) },
        ],
      },
      {
        Component: RequireAuth,
        children: [
      { index: true, ...page(() => import('@/core/dashboard/ApplicationLauncherPage')) },
      { path: 'companies/new', ...page(() => import('@/core/dashboard/CreateCompanyPage')) },
      { path: 'apps/van-sales', ...page(() => import('@/core/apps/VanSalesDashboardPage')) },
      { path: 'apps/:key', ...page(() => import('@/core/apps/AppPlaceholderPage')) },
      {
        Component: RequireCompany,
        children: [
      {
        Component: AdminLayout,
        children: [
          { path: 'masters/fiscal-year', ...page(() => import('@/core/masters/FiscalYearMasterPage')) },
          { path: 'masters/tax', ...page(() => import('@/core/taxes/TaxMasterPage')) },
          { path: 'masters/:masterType', ...page(() => import('@/core/masters/MasterListPage')) },
          { path: 'catalog', ...page(() => import('@/core/catalog')) },
          { path: 'accounts', ...page(() => import('@/core/accounts')) },
          { path: 'sales/invoices', ...page(() => import('@/core/sales/SalesInvoiceListPage')) },
          { path: 'sales/invoices/new', ...page(() => import('@/core/sales/SalesInvoicePage')) },
          { path: 'sales/documents/:documentType', ...page(() => import('@/core/sales/SalesDocumentListPage')) },
          { path: 'purchases/invoices', ...page(() => import('@/core/purchases/PurchaseInvoiceListPage')) },
          { path: 'purchases/invoices/new', ...page(() => import('@/core/purchases/PurchaseInvoicePage')) },
          { path: 'purchases/documents/:documentType', ...page(() => import('@/core/purchases/PurchaseDocumentListPage')) },
          { path: 'inventory/documents/:documentType', ...page(() => import('@/core/inventory/InventoryDocumentListPage')) },
          { path: 'accounting/documents/:documentType', ...page(() => import('@/core/accounting/AccountingDocumentListPage')) },
          { path: 'customers', ...page(() => import('@/core/customers')) },
          { path: 'orders', ...page(() => import('@/core/orders')) },
          { path: 'reports', ...page(() => import('@/core/reports')) },
          { path: 'reports/sales', ...page(() => import('@/core/reports/SalesReportPage')) },
          { path: 'tools/barcode-designer', ...page(() => import('@/core/tools/BarcodeDesignerPage')) },
          { path: 'tools/invoice-settings', ...page(() => import('@/core/tools/InvoiceSettingsPage')) },
          { path: 'tools/pos-invoice-settings', ...page(() => import('@/core/tools/PosInvoiceSettingsPage')) },
          { path: 'tools/voucher-series', ...page(() => import('@/core/tools/VoucherSeriesMasterPage')) },
          { path: 'settings', ...page(() => import('@/core/settings')) },
          ...laundryRoutes,
          ...supermarketRoutes,
          ...restaurantRoutes,
          ...zohoCrmRoutes,
        ],
      },
      {
        path: 'pos',
        Component: PosLayout,
        children: [{ index: true, ...page(() => import('@/core/pos')) }, ...restaurantPosRoutes],
      },
        ],
      },
        ],
      },
    ],
  },
])
