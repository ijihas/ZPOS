// Icon, tint and route per application key, shared by the launcher, the sidebar and the settings pages.
import { Boxes, ConciergeBell, Dumbbell, LayoutGrid, ShoppingCart, Truck, Users, Utensils, WashingMachine, type LucideIcon } from 'lucide-react'

type AppVisual = { Icon: LucideIcon; tint: string; path?: string }

const visuals: Record<string, AppVisual> = {
  'inventory-accounts': { Icon: Boxes, tint: 'bg-blue-50 text-blue-600', path: '/inventory' },
  laundry: { Icon: WashingMachine, tint: 'bg-teal-50 text-teal-600', path: '/laundry' },
  'retail-pos': { Icon: ShoppingCart, tint: 'bg-green-50 text-green-600', path: '/retail-pos' },
  restaurant: { Icon: Utensils, tint: 'bg-orange-50 text-orange-600', path: '/restaurant' },
  waiter: { Icon: ConciergeBell, tint: 'bg-red-50 text-red-600', path: '/pos/restaurant/waiter' },
  gym: { Icon: Dumbbell, tint: 'bg-purple-50 text-purple-600' },
  'van-sales': { Icon: Truck, tint: 'bg-cyan-50 text-cyan-600' },
  crm: { Icon: Users, tint: 'bg-indigo-50 text-indigo-600' },
}

const fallback: AppVisual = { Icon: LayoutGrid, tint: 'bg-gray-100 text-muted' }

export const appVisual = (key: string): AppVisual => visuals[key] ?? fallback

/** Where "Open application" goes: the module's own screens, or the placeholder page. */
export const appPath = (key: string) => appVisual(key).path ?? `/apps/${key}`
