// Routes contributed by the restaurant module: back-office pages plus waiter/kitchen screens under /pos.
import type { RouteObject } from 'react-router'

export const restaurantRoutes: RouteObject[] = [
  { path: 'restaurant', lazy: async () => ({ Component: (await import('./pages/RestaurantHomePage')).default }) },
]

export const restaurantPosRoutes: RouteObject[] = [
  { path: 'restaurant/waiter', lazy: async () => ({ Component: (await import('./waiter/WaiterPage')).default }) },
  { path: 'restaurant/kitchen', lazy: async () => ({ Component: (await import('./kitchen/KitchenDisplayPage')).default }) },
]
