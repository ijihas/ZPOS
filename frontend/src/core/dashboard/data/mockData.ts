// Mock companies and per-company application status used until the dashboard is wired to the API.
import type { AppModule, Company, ModuleStatus } from './types'

export const mockCompanies: Omit<Company, 'activeAppCount'>[] = [
  {
    id: 'c-fmt-001',
    name: 'Fresh Mart Trading',
    code: 'FMT-001',
    businessType: 'RetailAndDistribution',
    plan: 'Professional',
    status: 'Active',
    activeUserCount: 24,
  },
  {
    id: 'c-bcr-002',
    name: 'Bella Cucina Restaurant',
    code: 'BCR-002',
    businessType: 'Restaurant',
    plan: 'Basic',
    status: 'Active',
    activeUserCount: 11,
  },
  {
    id: 'c-sls-003',
    name: 'Sparkle Laundry Services',
    code: 'SLS-003',
    businessType: 'Laundry',
    plan: 'Basic',
    status: 'Suspended',
    activeUserCount: 6,
  },
]

/** The application catalogue (same order as the backend seed). */
export const mockCatalogue: Omit<AppModule, 'status'>[] = [
  { key: 'supermarket', icon: 'shopping-cart', tint: 'blue', requiresKeys: [] },
  { key: 'restaurant', icon: 'utensils', tint: 'orange', requiresKeys: [] },
  { key: 'laundry', icon: 'washing-machine', tint: 'teal', requiresKeys: [] },
  { key: 'gym', icon: 'dumbbell', tint: 'purple', requiresKeys: [] },
  { key: 'waiter', icon: 'concierge-bell', tint: 'red', requiresKeys: ['restaurant'] },
  { key: 'van-sales', icon: 'truck', tint: 'green', requiresKeys: [] },
  { key: 'crm', icon: 'users', tint: 'blue', requiresKeys: [] },
]

/** Active applications per company; anything not listed is NotEnabled. Mutated by the mock enable call. */
export const mockCompanyModules: Record<string, Record<string, ModuleStatus>> = {
  'c-fmt-001': { supermarket: 'Active', restaurant: 'Active', 'van-sales': 'Active' },
  'c-bcr-002': { restaurant: 'Active', waiter: 'Active' },
  'c-sls-003': { laundry: 'Active' },
}
