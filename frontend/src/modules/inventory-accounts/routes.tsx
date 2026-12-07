// Routes contributed by the Inventory & Accounts module (always on; mounted inside AppShell behind RequireModule).
// Items, purchases, stock and the books arrive in Phases 3–5; for now the home is a placeholder.
import type { RouteObject } from 'react-router'

export const inventoryAccountsRoutes: RouteObject[] = [
  { path: 'inventory', lazy: async () => ({ Component: (await import('./pages/InventoryHomePage')).default }) },
]
