// API calls and TanStack Query hooks for the Retail POS module.
import { useQuery } from '@tanstack/react-query'
import { api } from '@/shared/api/client'

export const retailPosKeys = { all: ['retail-pos'] as const }

export function useRetailPosPing() {
  return useQuery({ queryKey: [...retailPosKeys.all, 'ping'], queryFn: () => api.get<string>('/retail-pos/ping') })
}
