// Settings API: branches, staff, roles/permissions and the subscription (all company-scoped).
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/shared/api/client'
import { useSession } from '@/shared/api/session'
import { dashboardKeys } from '@/core/dashboard/hooks/useDashboard'
import type { SubscriptionSummary } from '@/core/dashboard/data/types'

export type BranchStatus = 'Active' | 'Inactive'

export type Branch = {
  id: string
  name: string
  code: string
  address: string | null
  phone: string | null
  isHeadOffice: boolean
  status: BranchStatus
}

export type SaveBranch = { name: string; code?: string; address?: string; phone?: string; status?: BranchStatus }

export type Staff = {
  membershipId: string
  userId: string
  fullName: string
  email: string | null
  username: string | null
  phone: string | null
  roleId: string
  role: string
  isOwner: boolean
  allBranches: boolean
  branchIds: string[]
  isActive: boolean
  hasPin: boolean
  pinLocked: boolean
  joinedAt: string
}

export type CreateStaff = {
  fullName: string
  roleId: string
  email?: string
  username?: string
  phone?: string
  password?: string
  pin?: string
  allBranches: boolean
  branchIds: string[]
}

export type UpdateStaff = { roleId: string; allBranches: boolean; branchIds: string[] }

export type SystemRole = 'Owner' | 'Manager' | 'Cashier' | 'Waiter' | 'Staff'

export type Role = {
  id: string
  name: string
  systemRole: SystemRole | null
  isOwner: boolean
  permissions: string[]
  memberCount: number
  /** Largest discount (percent) the role may give; the Owner is always 100. */
  maxDiscountPercent: number
}

export type PermissionInfo = { key: string; group: string; ownerOnly: boolean }

export type Plan = {
  key: string
  name: string
  maxBranches: number
  maxUsers: number
  allowedModuleKeys: string[]
  monthlyPrices: Record<string, number>
}

export type CompanySubscription = { subscription: SubscriptionSummary; plan: Plan; usage: { branches: number; activeUsers: number } }

const useCompanyId = () => useSession()?.companyId ?? null

export const settingsKeys = {
  branches: (companyId: string | null) => ['branches', companyId] as const,
  staff: (companyId: string | null) => ['staff', companyId] as const,
  roles: (companyId: string | null) => ['roles', companyId] as const,
  permissions: ['permissions'] as const,
  subscription: (companyId: string | null) => ['subscription', companyId] as const,
}

// ---- Branches -------------------------------------------------------------------------------------

/** Branches the user can access (the server filters by branch access). */
export function useBranches() {
  const companyId = useCompanyId()
  return useQuery({ queryKey: settingsKeys.branches(companyId), queryFn: () => api.get<Branch[]>('/branches'), enabled: !!companyId })
}

function useInvalidate() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return (...keys: ('branches' | 'staff' | 'roles' | 'subscription' | 'companies')[]) =>
    Promise.all(
      keys.map((key) =>
        queryClient.invalidateQueries({
          queryKey: key === 'companies' ? dashboardKeys.companies : settingsKeys[key](companyId),
        }),
      ),
    )
}

export function useSaveBranch() {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: ({ id, ...body }: SaveBranch & { id?: string }) => (id ? api.put<Branch>(`/branches/${id}`, body) : api.post<Branch>('/branches', body)),
    onSuccess: () => invalidate('branches', 'subscription'),
  })
}

export function useDeleteBranch() {
  const invalidate = useInvalidate()
  return useMutation({ mutationFn: (id: string) => api.delete<void>(`/branches/${id}`), onSuccess: () => invalidate('branches', 'subscription') })
}

export function useSetHeadOffice() {
  const invalidate = useInvalidate()
  return useMutation({ mutationFn: (id: string) => api.post<void>(`/branches/${id}/set-head-office`), onSuccess: () => invalidate('branches') })
}

// ---- Staff ----------------------------------------------------------------------------------------

export function useStaff() {
  const companyId = useCompanyId()
  return useQuery({ queryKey: settingsKeys.staff(companyId), queryFn: () => api.get<Staff[]>('/staff'), enabled: !!companyId })
}

export function useCreateStaff() {
  const invalidate = useInvalidate()
  return useMutation({ mutationFn: (body: CreateStaff) => api.post<Staff>('/staff', body), onSuccess: () => invalidate('staff', 'roles', 'subscription', 'companies') })
}

export function useUpdateStaff() {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: ({ membershipId, ...body }: UpdateStaff & { membershipId: string }) => api.put<Staff>(`/staff/${membershipId}`, body),
    onSuccess: () => invalidate('staff', 'roles'),
  })
}

export function useSetStaffActive() {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: ({ membershipId, active }: { membershipId: string; active: boolean }) =>
      api.post<Staff>(`/staff/${membershipId}/${active ? 'reactivate' : 'deactivate'}`),
    onSuccess: () => invalidate('staff', 'roles', 'subscription', 'companies'),
  })
}

export function useSetStaffPin() {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: ({ membershipId, pin }: { membershipId: string; pin: string }) => api.put<void>(`/staff/${membershipId}/pin`, { pin }),
    onSuccess: () => invalidate('staff'),
  })
}

// ---- Roles ----------------------------------------------------------------------------------------

export function useRoles() {
  const companyId = useCompanyId()
  return useQuery({ queryKey: settingsKeys.roles(companyId), queryFn: () => api.get<Role[]>('/roles'), enabled: !!companyId })
}

export function usePermissionCatalogue() {
  const companyId = useCompanyId()
  return useQuery({ queryKey: settingsKeys.permissions, queryFn: () => api.get<PermissionInfo[]>('/roles/permissions'), enabled: !!companyId, staleTime: Infinity })
}

export function useUpdateRolePermissions() {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: ({ roleId, permissions }: { roleId: string; permissions: string[] }) => api.put<Role>(`/roles/${roleId}/permissions`, { permissions }),
    onSuccess: () => invalidate('roles'),
  })
}

// ---- Subscription ---------------------------------------------------------------------------------

export function useSubscription() {
  const companyId = useCompanyId()
  return useQuery({
    queryKey: settingsKeys.subscription(companyId),
    queryFn: () => api.get<CompanySubscription>('/subscription'),
    enabled: !!companyId,
  })
}
