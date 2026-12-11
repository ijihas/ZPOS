// Icon and tint per application, shared by the app cards and the create-company picker.
import { ConciergeBell, Dumbbell, ShoppingCart, Truck, Users, Utensils, WashingMachine, type LucideIcon } from 'lucide-react'
import type { AppIcon, AppTint } from '../data/types'

export const appIcons: Record<AppIcon, LucideIcon> = {
  'shopping-cart': ShoppingCart,
  utensils: Utensils,
  'washing-machine': WashingMachine,
  dumbbell: Dumbbell,
  'concierge-bell': ConciergeBell,
  truck: Truck,
  users: Users,
}

export const appTints: Record<AppTint, string> = {
  blue: 'bg-blue-50 text-blue-600',
  orange: 'bg-orange-50 text-orange-600',
  teal: 'bg-teal-50 text-teal-600',
  purple: 'bg-purple-50 text-purple-600',
  red: 'bg-red-50 text-red-600',
  green: 'bg-green-50 text-green-600',
}
