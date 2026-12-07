// Companies API: reference data for the sign-up and create-company forms, and company creation (spec 4.1 step 5).
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { startSession } from '@/core/auth/api'
import type { Company, TaxMode } from '@/core/dashboard/data/types'
import { api } from '@/shared/api/client'
import type { Session } from '@/shared/api/session'

export type Country = {
  code: string
  name: string
  currency: string
  timezone: string
  taxMode: TaxMode
  /** International calling code with "+", e.g. "+91". */
  dialCode: string
  /** Allowed lengths of the national number. */
  phoneDigits: number[]
  /** "GSTIN" in India, "TRN" in the GCC. */
  taxNumberLabel: string
}

export type NewCompany = {
  name: string
  country: string
  currency?: string
  timezone?: string
  industry?: string
  taxRegistrationNo?: string
  address?: string
}

export function useCountries() {
  return useQuery({ queryKey: ['reference', 'countries'], queryFn: () => api.get<Country[]>('/companies/countries'), staleTime: Infinity })
}

export function useIndustries() {
  return useQuery({ queryKey: ['reference', 'industries'], queryFn: () => api.get<string[]>('/companies/industries'), staleTime: Infinity })
}

/** Creates the company; the response carries a session already inside it (head office), which becomes the current one. */
export function useCreateCompany() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: NewCompany) => api.post<{ company: Company; session: Session }>('/companies', input),
    onSuccess: ({ session }) => startSession(queryClient, session),
  })
}
