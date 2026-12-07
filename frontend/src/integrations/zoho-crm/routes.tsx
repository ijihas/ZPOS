// Routes contributed by the Zoho CRM integration (settings page under /integrations).
import type { RouteObject } from 'react-router'

export const zohoCrmRoutes: RouteObject[] = [
  { path: 'integrations/zoho-crm', lazy: async () => ({ Component: (await import('./pages/ZohoCrmSettingsPage')).default }) },
]
