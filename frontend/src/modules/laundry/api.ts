// API calls and TanStack Query hooks for the laundry module.
import { useQuery } from '@tanstack/react-query'
import { api } from '@/shared/api/client'

export const laundryKeys = { all: ['laundry'] as const }

export function useLaundryPing() {
  return useQuery({ queryKey: [...laundryKeys.all, 'ping'], queryFn: () => api.get<string>('/laundry/ping') })
}
