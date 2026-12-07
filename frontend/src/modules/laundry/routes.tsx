// Routes contributed by the laundry module (mounted inside AdminLayout); pages load lazily.
import type { RouteObject } from 'react-router'

export const laundryRoutes: RouteObject[] = [
  { path: 'laundry', lazy: async () => ({ Component: (await import('./pages/LaundryHomePage')).default }) },
]
