// Company settings API (Phase 3, spec 5.1–5.6): business profile and logo, tax and receipt settings, document
// numbering, payment methods, the tax preview and the max discount per role. All company-scoped.
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { dashboardKeys } from '@/core/dashboard/hooks/useDashboard'
import type { TaxMode } from '@/core/dashboard/data/types'
import { api } from '@/shared/api/client'
import { useSession } from '@/shared/api/session'
import { settingsKeys, type Role } from './api'

export type CompanyProfile = {
  id: string
  name: string
  code: string
  industry: string | null
  country: string
  currency: string
  timezone: string
  defaultLanguage: string
  address: string | null
  phone: string | null
  email: string | null
  taxRegistrationNo: string | null
  stateCode: string | null
  logoUrl: string | null
}

export type UpdateCompanyProfile = {
  name: string
  industry?: string
  currency?: string
  timezone?: string
  defaultLanguage?: string
  address?: string
  phone?: string
  email?: string
  taxRegistrationNo?: string
  stateCode?: string
}

export type TaxSettings = {
  taxMode: TaxMode
  /** The regime the country uses when registered: the only choice besides None. */
  registeredTaxMode: TaxMode
  pricesIncludeTax: boolean
  defaultTaxRate: number
  allowedRates: number[]
  stateCode: string | null
  taxRegistrationNo: string | null
  taxNumberLabel: string
}

export type ReceiptSettings = { header: string | null; footer: string | null; showLogo: boolean; showTaxBreakdown: boolean; bilingual: boolean }

export type NumberingRule = {
  documentType: string
  prefix: string
  padding: number
  includeBranchCode: boolean
  includeFinancialYear: boolean
  financialYearStartMonth: number
  /** Today's financial-year label, e.g. "2627" (April–March) or "2026". */
  currentFinancialYear: string
  headOfficeCode: string
  example: string
}

export type PaymentMethodKind = 'Cash' | 'Card' | 'Upi' | 'BankTransfer' | 'Wallet' | 'Credit' | 'Other'

export type PaymentMethod = {
  id: string
  kind: PaymentMethodKind
  name: string
  isActive: boolean
  asksForReference: boolean
  sortOrder: number
  isBuiltIn: boolean
}

export type SavePaymentMethod = { kind: PaymentMethodKind; name: string; isActive: boolean; asksForReference: boolean; sortOrder?: number }

export type IndiaState = { code: string; name: string }

export type Discount = { kind: 'Amount' | 'Percent'; value: number }

export type TaxLineRequest = { quantity: number; unitPrice: number; taxRate?: number; discount?: Discount; hsnSac?: string; key?: string }

export type TaxRateSummary = { rate: number; taxable: number; cgst: number; sgst: number; igst: number; vat: number; tax: number }

export type TaxLineResult = {
  key: string | null
  quantity: number
  unitPrice: number
  gross: number
  lineDiscount: number
  billDiscount: number
  taxRate: number
  taxable: number
  tax: number
  total: number
}

export type TaxCalculation = {
  taxMode: TaxMode
  pricesIncludeTax: boolean
  interState: boolean
  currency: string
  result: {
    lines: TaxLineResult[]
    summary: TaxRateSummary[]
    subtotal: number
    lineDiscountTotal: number
    billDiscountTotal: number
    taxableTotal: number
    taxTotal: number
    roundingAdjustment: number
    grandTotal: number
  }
}

const useCompanyId = () => useSession()?.companyId ?? null

export const companySettingsKeys = {
  profile: (c: string | null) => ['settings', c, 'profile'] as const,
  tax: (c: string | null) => ['settings', c, 'tax'] as const,
  receipt: (c: string | null) => ['settings', c, 'receipt'] as const,
  numbering: (c: string | null) => ['settings', c, 'numbering'] as const,
  paymentMethods: (c: string | null) => ['settings', c, 'payment-methods'] as const,
  indiaStates: ['reference', 'india-states'] as const,
}

function useCompanyQuery<T>(key: (c: string | null) => readonly unknown[], path: string) {
  const companyId = useCompanyId()
  return useQuery({ queryKey: key(companyId), queryFn: () => api.get<T>(path), enabled: !!companyId })
}

/** A mutation that replaces the cached value with the server's answer (and refreshes the company list for profile changes). */
function useSettingsMutation<TInput, TResult>(key: (c: string | null) => readonly unknown[], fn: (input: TInput) => Promise<TResult>, alsoCompanies = false) {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: fn,
    onSuccess: (result) => {
      queryClient.setQueryData(key(companyId), result)
      if (alsoCompanies) void queryClient.invalidateQueries({ queryKey: dashboardKeys.companies })
    },
  })
}

// ---- Profile & logo ---------------------------------------------------------------------------------

export const useCompanyProfile = () => useCompanyQuery<CompanyProfile>(companySettingsKeys.profile, '/settings/profile')

export const useUpdateCompanyProfile = () =>
  useSettingsMutation(companySettingsKeys.profile, (body: UpdateCompanyProfile) => api.put<CompanyProfile>('/settings/profile', body), true)

export const useUploadLogo = () =>
  useSettingsMutation(companySettingsKeys.profile, (file: File) => api.upload<CompanyProfile>('/settings/logo', file), true)

export const useRemoveLogo = () => useSettingsMutation(companySettingsKeys.profile, () => api.delete<CompanyProfile>('/settings/logo'), true)

export function useIndiaStates(enabled: boolean) {
  return useQuery({
    queryKey: companySettingsKeys.indiaStates,
    queryFn: () => api.get<IndiaState[]>('/settings/india-states'),
    enabled,
    staleTime: Infinity,
  })
}

// ---- Tax & receipt ----------------------------------------------------------------------------------

export const useTaxSettings = () => useCompanyQuery<TaxSettings>(companySettingsKeys.tax, '/settings/tax')

export function useUpdateTaxSettings() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: (body: { taxMode: TaxMode; pricesIncludeTax: boolean; defaultTaxRate: number }) => api.put<TaxSettings>('/settings/tax', body),
    onSuccess: (saved) => {
      queryClient.setQueryData(companySettingsKeys.tax(companyId), saved)
      // Previews were calculated with the old rules; the company list carries the tax mode.
      void queryClient.invalidateQueries({ queryKey: ['settings', companyId, 'tax-preview'] })
      void queryClient.invalidateQueries({ queryKey: dashboardKeys.companies })
    },
  })
}

export const useReceiptSettings = () => useCompanyQuery<ReceiptSettings>(companySettingsKeys.receipt, '/settings/receipt')

export const useUpdateReceiptSettings = () =>
  useSettingsMutation(companySettingsKeys.receipt, (body: ReceiptSettings) => api.put<ReceiptSettings>('/settings/receipt', body))

/** Server-side tax calculation with the company's rules (used by the receipt preview). */
export function useTaxPreview(lines: TaxLineRequest[], enabled: boolean) {
  const companyId = useCompanyId()
  return useQuery({
    queryKey: ['settings', companyId, 'tax-preview', lines],
    queryFn: () => api.post<TaxCalculation>('/tax/calculate', { lines }),
    enabled: !!companyId && enabled,
  })
}

// ---- Numbering --------------------------------------------------------------------------------------

export const useNumberingRules = () => useCompanyQuery<NumberingRule[]>(companySettingsKeys.numbering, '/settings/numbering')

export function useUpdateNumberingRule() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: ({ documentType, ...body }: Omit<NumberingRule, 'example' | 'financialYearStartMonth' | 'currentFinancialYear' | 'headOfficeCode'>) =>
      api.put<NumberingRule>(`/settings/numbering/${documentType}`, body),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: companySettingsKeys.numbering(companyId) }),
  })
}

export function useUpdateFinancialYear() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: (startMonth: number) => api.put<void>('/settings/numbering/financial-year', { startMonth }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: companySettingsKeys.numbering(companyId) }),
  })
}

// ---- Payment methods --------------------------------------------------------------------------------

export const usePaymentMethods = () => useCompanyQuery<PaymentMethod[]>(companySettingsKeys.paymentMethods, '/settings/payment-methods')

export function useSavePaymentMethod() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: ({ id, ...body }: SavePaymentMethod & { id?: string }) =>
      id ? api.put<PaymentMethod>(`/settings/payment-methods/${id}`, body) : api.post<PaymentMethod>('/settings/payment-methods', body),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: companySettingsKeys.paymentMethods(companyId) }),
  })
}

export function useDeletePaymentMethod() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: (id: string) => api.delete<void>(`/settings/payment-methods/${id}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: companySettingsKeys.paymentMethods(companyId) }),
  })
}

// ---- Max discount per role --------------------------------------------------------------------------

export function useUpdateRoleDiscount() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: ({ roleId, maxDiscountPercent }: { roleId: string; maxDiscountPercent: number }) =>
      api.put<Role>(`/roles/${roleId}/discount`, { maxDiscountPercent }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: settingsKeys.roles(companyId) }),
  })
}
