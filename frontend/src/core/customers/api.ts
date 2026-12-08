// Customers API (spec 5.4): search, lookup, detail, create/edit, credit limit, delete. Company-scoped.
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/shared/api/client'
import { useSession } from '@/shared/api/session'

export type CustomerAddress = { id?: string | null; label: string | null; line: string; city: string | null; postalCode: string | null; isDefault: boolean }

export type Customer = {
  id: string
  name: string
  phone: string
  alternatePhone: string | null
  email: string | null
  taxNumber: string | null
  stateCode: string | null
  notes: string | null
  tags: string[]
  preferredLanguage: string | null
  creditLimit: number | null
  /** Owed by the customer (positive) or paid in advance (negative). */
  balance: number
  availableCredit: number | null
  addresses: CustomerAddress[]
  createdAt: string
}

export type CustomerListItem = Pick<Customer, 'id' | 'name' | 'phone' | 'email' | 'tags' | 'balance' | 'creditLimit'>

export type CustomerPage = { items: CustomerListItem[]; total: number; page: number; pageSize: number }

export type SaveCustomer = {
  name: string
  phone: string
  alternatePhone?: string
  email?: string
  taxNumber?: string
  stateCode?: string
  notes?: string
  tags: string[]
  preferredLanguage?: string
  addresses: CustomerAddress[]
}

const useCompanyId = () => useSession()?.companyId ?? null

export const customerKeys = {
  all: (c: string | null) => ['customers', c] as const,
  list: (c: string | null, search: string, tag: string, page: number) => ['customers', c, 'list', search, tag, page] as const,
  detail: (c: string | null, id: string) => ['customers', c, 'detail', id] as const,
  tags: (c: string | null) => ['customers', c, 'tags'] as const,
}

export const CUSTOMER_PAGE_SIZE = 25

export function useCustomers(search: string, tag: string, page: number) {
  const companyId = useCompanyId()
  const params = new URLSearchParams({ page: String(page), pageSize: String(CUSTOMER_PAGE_SIZE) })
  if (search) params.set('search', search)
  if (tag) params.set('tag', tag)
  return useQuery({
    queryKey: customerKeys.list(companyId, search, tag, page),
    queryFn: () => api.get<CustomerPage>(`/customers?${params}`),
    enabled: !!companyId,
    placeholderData: keepPreviousData,
  })
}

export function useCustomer(id: string) {
  const companyId = useCompanyId()
  return useQuery({ queryKey: customerKeys.detail(companyId, id), queryFn: () => api.get<Customer>(`/customers/${id}`), enabled: !!companyId })
}

export function useCustomerTags() {
  const companyId = useCompanyId()
  return useQuery({ queryKey: customerKeys.tags(companyId), queryFn: () => api.get<string[]>('/customers/tags'), enabled: !!companyId })
}

function useRefreshCustomers() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return (saved?: Customer) => {
    if (saved) queryClient.setQueryData(customerKeys.detail(companyId, saved.id), saved)
    return queryClient.invalidateQueries({ queryKey: customerKeys.all(companyId), predicate: (q) => q.queryKey[2] !== 'detail' || q.queryKey[3] !== saved?.id })
  }
}

export function useSaveCustomer() {
  const refresh = useRefreshCustomers()
  return useMutation({
    mutationFn: ({ id, ...body }: SaveCustomer & { id?: string }) => (id ? api.put<Customer>(`/customers/${id}`, body) : api.post<Customer>('/customers', body)),
    onSuccess: (saved) => refresh(saved),
  })
}

export function useUpdateCreditLimit() {
  const refresh = useRefreshCustomers()
  return useMutation({
    mutationFn: ({ id, creditLimit }: { id: string; creditLimit: number | null }) => api.put<Customer>(`/customers/${id}/credit-limit`, { creditLimit }),
    onSuccess: (saved) => refresh(saved),
  })
}

export function useDeleteCustomer() {
  const refresh = useRefreshCustomers()
  return useMutation({ mutationFn: (id: string) => api.delete<void>(`/customers/${id}`), onSuccess: () => refresh() })
}

/** Stored numbers are national digits unless they start with "+": show local ones with the company's dial code. */
export const displayPhone = (phone: string | null, dialCode: string | undefined) =>
  phone && !phone.startsWith('+') && dialCode ? `${dialCode} ${phone}` : phone
