// API calls and TanStack Query hooks for the supermarket module.
import { useQuery } from '@tanstack/react-query'
import { api } from '@/shared/api/client'

export const supermarketKeys = { all: ['supermarket'] as const }

export function useSupermarketPing() {
  return useQuery({ queryKey: [...supermarketKeys.all, 'ping'], queryFn: () => api.get<string>('/supermarket/ping') })
}
