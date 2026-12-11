// Installed modules for the current tenant; hardcoded until the module registry API exists.
export type InstalledModule = {
  key: string
  name: string
  description: string
  path: string
  kind: 'shop' | 'integration'
}

export const installedModules: InstalledModule[] = [
  { key: 'laundry', name: 'Laundry', description: 'Tickets, garment tracking and delivery.', path: '/laundry', kind: 'shop' },
  { key: 'supermarket', name: 'Inventory & Accounting', description: 'Manage inventory, stock and accounting operations.', path: '/supermarket', kind: 'shop' },
  { key: 'restaurant', name: 'Restaurant', description: 'Tables, waiters and kitchen tickets.', path: '/restaurant', kind: 'shop' },
  { key: 'zoho-crm', name: 'Zoho CRM', description: 'Sync customers to Zoho CRM.', path: '/integrations/zoho-crm', kind: 'integration' },
]
