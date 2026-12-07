// Routes contributed by the laundry module (mounted inside AppShell behind RequireModule); pages load lazily.
import type { RouteObject } from 'react-router'

export const laundryRoutes: RouteObject[] = [
  { path: 'laundry', lazy: async () => ({ Component: (await import('./pages/LaundryHomePage')).default }) },
]
