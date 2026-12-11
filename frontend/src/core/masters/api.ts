// Server data for the Master screens (company, branch, supplier, category, stock location): list rows in one shape
// for the shared list, plus the save/delete calls of the add/edit dialog.
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/shared/api/client'
import { useSession } from '@/shared/api/session'

export const MASTER_KEYS = ['company', 'branch', 'supplier', 'category', 'stock-location'] as const
export type MasterKey = (typeof MASTER_KEYS)[number]
export const isMasterKey = (value: string | undefined): value is MasterKey => MASTER_KEYS.includes(value as MasterKey)

export type MasterStatus = 'Active' | 'Inactive'

/** One list row in a common shape; the screen turns `raw` into the master's cells. */
export type MasterRecord = { id: string; code: string; name: string; status: MasterStatus; raw: MasterRow }

export type ServerCompany = { id: string; code: string; name: string; taxRegistrationNo: string | null; status: 'Active' | 'Suspended' }
export type ServerBranch = { id: string; name: string; code: string; address: string | null; phone: string | null; isHeadOffice: boolean; status: MasterStatus }
export type ServerSupplier = {
  id: string; code: string; name: string; contactPerson: string | null; phone: string | null; email: string | null; address: string | null
  taxNumber: string | null; paymentTermsDays: number; openingBalance: number; balance: number; isActive: boolean
}
export type ServerCategory = { id: string; name: string; nameAr: string | null; itemCount: number; parentId: string | null; parentName: string | null; isActive: boolean }
export const STOCK_LOCATION_TYPES = ['Store', 'Warehouse', 'Shelf', 'Transit', 'Other'] as const
export type StockLocationType = (typeof STOCK_LOCATION_TYPES)[number]
export type ServerStockLocation = { id: string; code: string; name: string; branchId: string; branchName: string; type: StockLocationType; isActive: boolean }

export type MasterRow =
  | { kind: 'company'; row: ServerCompany }
  | { kind: 'branch'; row: ServerBranch }
  | { kind: 'supplier'; row: ServerSupplier }
  | { kind: 'category'; row: ServerCategory }
  | { kind: 'stock-location'; row: ServerStockLocation }

const status = (active: boolean): MasterStatus => (active ? 'Active' : 'Inactive')

const masterKeys = {
  list: (companyId: string | null, master: MasterKey) => ['masters', companyId, master] as const,
  all: (companyId: string | null) => ['masters', companyId] as const,
}

async function loadRows(master: MasterKey): Promise<MasterRecord[]> {
  switch (master) {
    case 'company':
      return (await api.get<ServerCompany[]>('/companies/mine')).map((c) => ({ id: c.id, code: c.code, name: c.name, status: status(c.status === 'Active'), raw: { kind: 'company', row: c } }))
    case 'branch':
      return (await api.get<ServerBranch[]>('/branches')).map((b) => ({ id: b.id, code: b.code, name: b.name, status: b.status, raw: { kind: 'branch', row: b } }))
    case 'supplier':
      return (await api.get<ServerSupplier[]>('/inventory/suppliers')).map((x) => ({ id: x.id, code: x.code, name: x.name, status: status(x.isActive), raw: { kind: 'supplier', row: x } }))
    case 'category':
      return (await api.get<ServerCategory[]>('/inventory/categories')).map((c) => ({ id: c.id, code: '', name: c.name, status: status(c.isActive), raw: { kind: 'category', row: c } }))
    case 'stock-location':
      return (await api.get<ServerStockLocation[]>('/inventory/stock-locations')).map((l) => ({ id: l.id, code: l.code, name: l.name, status: status(l.isActive), raw: { kind: 'stock-location', row: l } }))
  }
}

export function useMasterRows(master: MasterKey | undefined) {
  const companyId = useSession()?.companyId ?? null
  return useQuery({
    queryKey: masterKeys.list(companyId, master ?? 'company'),
    queryFn: () => loadRows(master!),
    enabled: !!master && !!companyId,
  })
}

/** Branches and categories for the dialog's pickers. */
export function useBranchOptions(enabled: boolean) {
  const companyId = useSession()?.companyId ?? null
  return useQuery({ queryKey: ['masters', companyId, 'branch-options'], queryFn: () => api.get<ServerBranch[]>('/branches'), enabled: enabled && !!companyId })
}

export function useCategoryOptions(enabled: boolean) {
  const companyId = useSession()?.companyId ?? null
  return useQuery({ queryKey: ['masters', companyId, 'category-options'], queryFn: () => api.get<ServerCategory[]>('/inventory/categories'), enabled: enabled && !!companyId })
}

const endpoint: Record<Exclude<MasterKey, 'company'>, string> = {
  branch: '/branches',
  supplier: '/inventory/suppliers',
  category: '/inventory/categories',
  'stock-location': '/inventory/stock-locations',
}

export function useSaveMaster(master: Exclude<MasterKey, 'company'>) {
  const queryClient = useQueryClient()
  const companyId = useSession()?.companyId ?? null
  return useMutation({
    mutationFn: ({ id, body }: { id?: string; body: Record<string, unknown> }) =>
      id ? api.put<unknown>(`${endpoint[master]}/${id}`, body) : api.post<unknown>(endpoint[master], body),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: masterKeys.all(companyId) }),
  })
}

export function useDeleteMaster(master: Exclude<MasterKey, 'company'>) {
  const queryClient = useQueryClient()
  const companyId = useSession()?.companyId ?? null
  return useMutation({
    mutationFn: (id: string) => api.delete<void>(`${endpoint[master]}/${id}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: masterKeys.all(companyId) }),
  })
}
