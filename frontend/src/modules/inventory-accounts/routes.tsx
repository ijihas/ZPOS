// Routes of the Inventory & Accounts app (always on; mounted inside AppShell behind RequireModule). Inventory screens
// (Phase 4): items, suppliers, purchases, stock and reports; sales invoices (Phase 4B); each behind its permission.
// Accounts arrive in Phase 5.
import { Navigate, type RouteObject } from 'react-router'
import { RequirePermission } from '@/app/guards'

type PageModule = { default: React.ComponentType }
const page = (load: () => Promise<PageModule>): Pick<RouteObject, 'lazy'> => ({ lazy: async () => ({ Component: (await load()).default }) })
const guarded = (anyOf: string[], children: RouteObject[]): RouteObject => ({ element: <RequirePermission anyOf={anyOf} />, children })

export const inventoryAccountsRoutes: RouteObject[] = [
  {
    path: 'inventory',
    children: [
      { index: true, element: <Navigate to="items" replace /> },
      guarded(['sales.invoices.manage'], [
        { path: 'sales', ...page(() => import('./pages/SalesPage')) },
        { path: 'sales/new', ...page(() => import('./pages/SalesInvoicePage')) },
        { path: 'sales/:id', ...page(() => import('./pages/SalesInvoicePage')) },
        { path: 'sales/:id/print', ...page(() => import('./pages/SalesInvoicePrintPage')) },
      ]),
      guarded(['inventory.items.view'], [
        { path: 'items', ...page(() => import('./pages/ItemsPage')) },
      ]),
      guarded(['inventory.items.manage'], [
        { path: 'items/new', ...page(() => import('./pages/ItemFormPage')) },
        { path: 'items/:id', ...page(() => import('./pages/ItemFormPage')) },
      ]),
      guarded(['inventory.purchases.manage'], [
        { path: 'suppliers', ...page(() => import('./pages/SuppliersPage')) },
        { path: 'purchases', ...page(() => import('./pages/PurchasesPage')) },
        { path: 'purchases/invoices/new', ...page(() => import('./pages/PurchaseInvoicePage')) },
        { path: 'purchases/invoices/:id', ...page(() => import('./pages/PurchaseInvoicePage')) },
        { path: 'purchases/orders/new', ...page(() => import('./pages/PurchaseOrderPage')) },
        { path: 'purchases/orders/:id', ...page(() => import('./pages/PurchaseOrderPage')) },
        { path: 'purchases/returns/new', ...page(() => import('./pages/PurchaseReturnPage')) },
        { path: 'purchases/returns/:id', ...page(() => import('./pages/PurchaseReturnPage')) },
      ]),
      guarded(['inventory.stock.transfer', 'inventory.stock.adjust', 'inventory.reports.view'], [
        { path: 'stock', ...page(() => import('./pages/StockPage')) },
      ]),
      guarded(['inventory.stock.transfer'], [
        { path: 'stock/transfers/new', ...page(() => import('./pages/TransferPage')) },
        { path: 'stock/transfers/:id', ...page(() => import('./pages/TransferPage')) },
      ]),
      guarded(['inventory.stock.adjust'], [
        { path: 'stock/adjustments/new', ...page(() => import('./pages/AdjustmentPage')) },
        { path: 'stock/adjustments/:id', ...page(() => import('./pages/AdjustmentPage')) },
      ]),
      guarded(['inventory.reports.view'], [
        { path: 'reports', ...page(() => import('./pages/ReportsPage')) },
      ]),
    ],
  },
]
