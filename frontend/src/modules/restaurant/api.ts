// API calls and TanStack Query hooks for the restaurant module.
import { useQuery } from '@tanstack/react-query'
import { api } from '@/shared/api/client'

export const restaurantKeys = { all: ['restaurant'] as const }

export function useRestaurantPing() {
  return useQuery({ queryKey: [...restaurantKeys.all, 'ping'], queryFn: () => api.get<string>('/restaurant/ping') })
}
