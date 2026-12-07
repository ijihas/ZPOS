// Routes contributed by the Retail POS module (mounted inside AppShell behind RequireModule); pages load lazily.
import type { RouteObject } from 'react-router'

export const retailPosRoutes: RouteObject[] = [
  { path: 'retail-pos', lazy: async () => ({ Component: (await import('./pages/RetailPosHomePage')).default }) },
]
