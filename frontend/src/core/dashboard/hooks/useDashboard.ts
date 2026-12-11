// TanStack Query hooks over dashboardApi; components use these, never the API module directly.
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { createCompany, createCompanyProfile, getAppCatalogue, getCompanyModules, getMyCompanies } from '../data/dashboardApi'

export const dashboardKeys = {
  companies: ['dashboard', 'companies'] as const,
  catalogue: ['dashboard', 'catalogue'] as const,
  modules: (companyId: string) => ['dashboard', 'modules', companyId] as const,
}

export function useMyCompanies() {
  return useQuery({ queryKey: dashboardKeys.companies, queryFn: getMyCompanies })
}

export function useCompanyModules(companyId: string | undefined) {
  return useQuery({
    queryKey: dashboardKeys.modules(companyId ?? ''),
    queryFn: () => getCompanyModules(companyId!),
    enabled: !!companyId,
  })
}

export function useAppCatalogue(enabled: boolean) {
  return useQuery({ queryKey: dashboardKeys.catalogue, queryFn: getAppCatalogue, enabled, staleTime: Infinity })
}

export function useCreateCompany() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: createCompany,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: dashboardKeys.companies }),
  })
}

export function useCreateCompanyProfile() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: createCompanyProfile,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: dashboardKeys.companies }),
  })
}
