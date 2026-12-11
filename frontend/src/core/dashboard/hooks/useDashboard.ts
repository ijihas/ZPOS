// TanStack Query hooks over dashboardApi; components use these, never the API module directly.
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { startSession } from '@/core/auth/api'
import { useSession } from '@/shared/api/session'
import { createCompanyProfile, getCompanyModules, getMyCompanies } from '../data/dashboardApi'

export const dashboardKeys = {
  companies: ['dashboard', 'companies'] as const,
  modules: (companyId: string) => ['dashboard', 'modules', companyId] as const,
}

export function useMyCompanies() {
  return useQuery({ queryKey: dashboardKeys.companies, queryFn: getMyCompanies })
}

/** The company's applications; loads once the session is switched to that company (the API needs its token). */
export function useCompanyModules(companyId: string | undefined) {
  const session = useSession()
  return useQuery({
    queryKey: dashboardKeys.modules(companyId ?? ''),
    queryFn: getCompanyModules,
    enabled: !!companyId && session?.companyId === companyId,
  })
}

/** The company in the current session, from the user's list. */
export function useCurrentCompany() {
  const session = useSession()
  const companies = useMyCompanies()
  return { ...companies, data: companies.data?.find((c) => c.id === session?.companyId) }
}

/** Formats amounts in the current company's currency and the UI language (the currency's own decimals: AED 2, BHD 3). */
export function useMoney() {
  const { i18n } = useTranslation()
  const currency = useCurrentCompany().data?.currency ?? 'USD'
  const format = new Intl.NumberFormat(i18n.resolvedLanguage === 'ar' ? 'ar-AE' : 'en-US', { style: 'currency', currency })
  const digits = format.resolvedOptions().maximumFractionDigits ?? 2
  return { currency, digits, step: 1 / 10 ** digits, format: (value: number) => format.format(value) }
}

export function useCreateCompanyProfile() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: createCompanyProfile,
    // Continue in the new company (the launcher then shows it and its applications).
    onSuccess: ({ session }) => startSession(queryClient, session),
  })
}
