// Onboarding API: reference data (countries, business types) and company creation (spec 4.1).
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { selectCompany } from '@/core/auth/api'
import type { BusinessType, Company, TaxMode } from '@/core/dashboard/data/types'
import { api } from '@/shared/api/client'

export type Country = { code: string; name: string; currency: string; timezone: string; taxMode: TaxMode }

export type BusinessTypeInfo = { type: BusinessType; moduleKey: string | null; comingSoon: boolean }

export type NewCompany = {
  name: string
  businessType: BusinessType
  country: string
  currency?: string
  timezone?: string
  taxRegistrationNo?: string
  defaultLanguage?: string
}

export function useCountries() {
  return useQuery({ queryKey: ['reference', 'countries'], queryFn: () => api.get<Country[]>('/companies/countries'), staleTime: Infinity })
}

export function useBusinessTypes() {
  return useQuery({ queryKey: ['reference', 'business-types'], queryFn: () => api.get<BusinessTypeInfo[]>('/companies/business-types'), staleTime: Infinity })
}

/** Creates the company, then switches the session to it (head office branch). */
export function useCreateCompany() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (input: NewCompany) => {
      const company = await api.post<Company>('/companies', input)
      await selectCompany(queryClient, company.id)
      return company
    },
  })
}
