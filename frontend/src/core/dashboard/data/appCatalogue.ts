// The launcher's applications (order, icon, colour) and how their keys map to the server's module keys.
import type { AppModule } from './types'

export const appCatalogue: Omit<AppModule, 'status'>[] = [
  { key: 'supermarket', icon: 'shopping-cart', tint: 'blue', requiresKeys: [] },
  { key: 'restaurant', icon: 'utensils', tint: 'orange', requiresKeys: [] },
  { key: 'laundry', icon: 'washing-machine', tint: 'teal', requiresKeys: [] },
  { key: 'gym', icon: 'dumbbell', tint: 'purple', requiresKeys: [] },
  { key: 'waiter', icon: 'concierge-bell', tint: 'red', requiresKeys: ['restaurant'] },
  { key: 'van-sales', icon: 'truck', tint: 'green', requiresKeys: [] },
  { key: 'crm', icon: 'users', tint: 'blue', requiresKeys: [] },
]

/** "Inventory & Accounting" is the server's inventory-accounts module; the other keys are the same. */
const serverKeys: Record<string, string> = { supermarket: 'inventory-accounts' }

export const serverKeyFor = (appKey: string) => serverKeys[appKey] ?? appKey
export const appKeyFor = (serverKey: string) => Object.entries(serverKeys).find(([, s]) => s === serverKey)?.[0] ?? serverKey
