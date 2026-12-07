// TanStack Query hooks for companies and modules; components use these, never the API module directly.
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@/shared/api/session'
import { disableModule, enableModule, getCompanyModules, getModuleCatalogue, getMyCompanies } from '../data/dashboardApi'

export const dashboardKeys = {
  companies: ['companies', 'mine'] as const,
  modules: (companyId: string | null | undefined) => ['modules', companyId] as const,
  catalogue: ['modules', 'catalogue'] as const,
}

export function useMyCompanies() {
  const session = useSession()
  return useQuery({ queryKey: dashboardKeys.companies, queryFn: getMyCompanies, enabled: !!session })
}

/** The company of the current token, from the "mine" list. */
export function useCurrentCompany() {
  const session = useSession()
  const companies = useMyCompanies()
  return { ...companies, data: companies.data?.find((c) => c.id === session?.companyId) }
}

/** Modules need a company token; the query follows the selected company. */
export function useCompanyModules() {
  const session = useSession()
  return useQuery({
    queryKey: dashboardKeys.modules(session?.companyId),
    queryFn: getCompanyModules,
    enabled: !!session?.companyId,
  })
}

export function useActiveModuleKeys(): Set<string> | undefined {
  const modules = useCompanyModules()
  return modules.data ? new Set(modules.data.filter((m) => m.status === 'Active').map((m) => m.key)) : undefined
}

export function useToggleModule() {
  const queryClient = useQueryClient()
  const session = useSession()
  return useMutation({
    mutationFn: ({ key, enable }: { key: string; enable: boolean }) => (enable ? enableModule(key) : disableModule(key)),
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: dashboardKeys.modules(session?.companyId) }),
        queryClient.invalidateQueries({ queryKey: dashboardKeys.companies }),
      ]),
  })
}

/** The application catalogue without a company (launcher empty state). */
export function useModuleCatalogue(enabled: boolean) {
  return useQuery({ queryKey: dashboardKeys.catalogue, queryFn: getModuleCatalogue, enabled, staleTime: 5 * 60_000 })
}
