// TanStack Query hooks over dashboardApi; components use these, never the API module directly.
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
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

export function useCreateCompanyProfile() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: createCompanyProfile,
    // Continue in the new company (the launcher then shows it and its applications).
    onSuccess: ({ session }) => startSession(queryClient, session),
  })
}
