// Customer Master data: the paged list (search, type), summary cards, full record for editing, save (with the credit
// limit, which has its own endpoint), delete and CSV import.
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/shared/api/client'
import { useSession } from '@/shared/api/session'

export type CustomerType = 'Retail' | 'Wholesale' | 'Vip'
export const CUSTOMER_TYPES: CustomerType[] = ['Retail', 'Wholesale', 'Vip']
export const PAGE_SIZE = 25

export type CustomerListItem = {
  id: string; code: string; name: string; phone: string; email: string | null; type: CustomerType; loyaltyPoints: number
  balance: number; creditLimit: number | null; isActive: boolean
}
export type CustomerPage = { items: CustomerListItem[]; total: number; page: number; pageSize: number }
export type CustomerSummary = { total: number; newThisMonth: number; vip: number; outstanding: number; withBalance: number; loyaltyPoints: number }
export type CustomerAddress = { id: string | null; label: string | null; line: string; city: string | null; postalCode: string | null; isDefault: boolean }
export type Customer = CustomerListItem & {
  nameAr: string | null; whatsApp: string | null; alternatePhone: string | null; taxNumber: string | null; stateCode: string | null
  notes: string | null; tags: string[]; preferredLanguage: string | null; country: string | null; paymentTermsDays: number
  openingBalance: number; addresses: CustomerAddress[]
}

/** The body of POST/PUT /api/customers. */
export type SaveCustomer = {
  code?: string; name: string; nameAr?: string; phone: string; whatsApp?: string; email?: string; type: CustomerType
  country?: string; taxNumber?: string; notes?: string; paymentTermsDays: number; openingBalance: number; loyaltyPoints: number
  isActive: boolean; addresses: { id: string | null; line: string; city?: string; isDefault: boolean }[]
  // Kept as they are on edit (not on this screen).
  alternatePhone?: string | null; stateCode?: string | null; tags?: string[]; preferredLanguage?: string | null
}

export type ImportResult = { created: number; errors: { row: number; field: string; message: string }[] }

const useCompanyId = () => useSession()?.companyId ?? null
const keys = {
  all: (c: string | null) => ['customers', c] as const,
  page: (c: string | null, search: string, type: CustomerType | '', page: number) => ['customers', c, 'list', search, type, page] as const,
  summary: (c: string | null) => ['customers', c, 'summary'] as const,
}

const listUrl = (search: string, type: CustomerType | '', page: number, pageSize = PAGE_SIZE) => {
  const p = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
  if (search) p.set('search', search)
  if (type) p.set('type', type)
  return `/customers?${p}`
}

export function useCustomerPage(search: string, type: CustomerType | '', page: number) {
  const companyId = useCompanyId()
  return useQuery({
    queryKey: keys.page(companyId, search, type, page),
    queryFn: () => api.get<CustomerPage>(listUrl(search, type, page)),
    enabled: !!companyId,
    placeholderData: keepPreviousData,
  })
}

export function useCustomerSummary() {
  const companyId = useCompanyId()
  return useQuery({ queryKey: keys.summary(companyId), queryFn: () => api.get<CustomerSummary>('/customers/summary'), enabled: !!companyId })
}

export const getCustomer = (id: string) => api.get<Customer>(`/customers/${id}`)

/** Every customer matching the filters (for the export), 100 at a time. */
export async function getAllCustomers(search: string, type: CustomerType | ''): Promise<CustomerListItem[]> {
  const all: CustomerListItem[] = []
  for (let page = 1; ; page++) {
    const result = await api.get<CustomerPage>(listUrl(search, type, page, 100))
    all.push(...result.items)
    if (all.length >= result.total || result.items.length === 0) return all
  }
}

export function useSaveCustomer() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: async ({ id, body, creditLimit, creditLimitChanged }: { id: string | null; body: SaveCustomer; creditLimit: number | null; creditLimitChanged: boolean }) => {
      const saved = id ? await api.put<Customer>(`/customers/${id}`, body) : await api.post<Customer>('/customers', body)
      return creditLimitChanged ? api.put<Customer>(`/customers/${saved.id}/credit-limit`, { creditLimit }) : saved
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all(companyId) }),
  })
}

export function useDeleteCustomer() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: (id: string) => api.delete<void>(`/customers/${id}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all(companyId) }),
  })
}

export function useImportCustomers() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: (rows: Partial<SaveCustomer>[]) => api.post<ImportResult>('/customers/import', { rows }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all(companyId) }),
  })
}
