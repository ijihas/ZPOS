// Routes contributed by the supermarket module (mounted inside AppShell behind RequireModule); pages load lazily.
import type { RouteObject } from 'react-router'

export const supermarketRoutes: RouteObject[] = [
  { path: 'supermarket', lazy: async () => ({ Component: (await import('./pages/SupermarketHomePage')).default }) },
]
