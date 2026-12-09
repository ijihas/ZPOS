// Inventory API (/api/inventory): items, categories, brands, suppliers, purchase orders/invoices/returns, transfers,
// adjustments, opening stock, attachments and reports. All company-scoped; query keys carry the company id.
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/shared/api/client'
import { useSession } from '@/shared/api/session'

// ---- Types -----------------------------------------------------------------------------------------------------------

export type ItemType = 'Stock' | 'Service' | 'NonStock'
export type StockState = 'InStock' | 'Low' | 'Out' | 'NotTracked'
export type DocumentStatus = 'Draft' | 'Posting' | 'Posted' | 'Cancelled'
export type PurchaseOrderStatus = 'Draft' | 'Open' | 'Closed' | 'Cancelled'
export type AdjustmentReason = 'Damage' | 'Expiry' | 'CountCorrection' | 'Theft' | 'Sample' | 'Other'
export type DiscountKind = 'Amount' | 'Percent'

export type ItemBarcode = { barcode: string; unit: string | null }
export type ItemUnit = { unit: string; factor: number; sellingPrice: number | null }

export type Item = {
  id: string
  code: string
  name: string
  nameAr: string | null
  type: ItemType
  categoryId: string | null
  categoryName: string | null
  brandId: string | null
  brandName: string | null
  baseUnit: string
  purchasePrice: number
  sellingPrice: number
  taxRate: number | null
  hsnSac: string | null
  reorderLevel: number
  imageUrl: string | null
  location: string | null
  description: string | null
  isActive: boolean
  barcodes: ItemBarcode[]
  units: ItemUnit[]
  stock: { branchId: string; branchName: string; quantity: number; averageCost: number; value: number }[]
  totalQuantity: number
}

export type ItemListItem = {
  id: string
  code: string
  name: string
  nameAr: string | null
  type: ItemType
  categoryName: string | null
  barcode: string | null
  baseUnit: string
  sellingPrice: number
  purchasePrice: number
  quantity: number
  reorderLevel: number
  imageUrl: string | null
  isActive: boolean
  stockState: StockState
}

export type ItemPage = {
  items: ItemListItem[]
  total: number
  page: number
  pageSize: number
  summary: { totalItems: number; lowStock: number; outOfStock: number; inventoryValue: number }
}

export type ItemFilters = { search?: string; categoryId?: string; type?: ItemType | ''; stock?: StockState | ''; active?: '' | 'true' | 'false'; page: number }

export type SaveItem = {
  code?: string
  name: string
  nameAr?: string
  type: ItemType
  categoryId?: string | null
  brandId?: string | null
  baseUnit: string
  purchasePrice: number
  sellingPrice: number
  taxRate?: number | null
  hsnSac?: string
  reorderLevel: number
  location?: string
  description?: string
  isActive: boolean
  barcodes: ItemBarcode[]
  units: ItemUnit[]
  openingStock?: { quantity: number; unitCost: number } | null
}

/** A product as offered on document lines (picker, scan). */
export type ItemPick = {
  id: string
  code: string
  name: string
  nameAr: string | null
  type: ItemType
  baseUnit: string
  barcode: string | null
  purchasePrice: number
  sellingPrice: number
  taxRate: number | null
  available: number
  averageCost: number
  units: ItemUnit[]
  matchedUnit: string | null
}

export type Category = { id: string; name: string; nameAr: string | null; itemCount: number }
export type Brand = { id: string; name: string; itemCount: number }

export type Supplier = {
  id: string
  code: string
  name: string
  contactPerson: string | null
  phone: string | null
  email: string | null
  address: string | null
  taxNumber: string | null
  stateCode: string | null
  paymentTermsDays: number
  openingBalance: number
  balance: number
  isActive: boolean
}

export type SaveSupplier = Omit<Supplier, 'id' | 'balance' | 'code' | 'stateCode'> & { code?: string; stateCode?: string | null }

export type Discount = { kind: DiscountKind; value: number }

export type PurchaseLineInput = {
  itemId: string
  unit?: string
  quantity: number
  freeQuantity?: number
  rate: number
  discount?: Discount | null
  taxRate?: number | null
  purchaseOrderLineId?: string | null
}

export type PurchaseLine = {
  id: string
  lineNo: number
  itemId: string
  itemCode: string
  itemName: string
  itemNameAr: string | null
  unit: string
  factor: number
  quantity: number
  freeQuantity: number
  rate: number
  discountKind: DiscountKind | null
  discountValue: number
  taxRate: number
  gross: number
  discountAmount: number
  taxable: number
  taxAmount: number
  total: number
  unitCost: number
  purchaseOrderLineId: string | null
  receivedQuantity: number
}

export type SupplierRef = { id: string; code: string; name: string; taxNumber: string | null; paymentTermsDays: number }

export type DuplicateInvoice = { id: string; number: string; date: string; grandTotal: number; status: DocumentStatus }

export type PurchaseInvoice = {
  id: string
  number: string
  status: DocumentStatus
  branchId: string
  branchName: string
  supplier: SupplierRef
  supplierInvoiceNumber: string
  supplierInvoiceDate: string
  date: string
  dueDate: string | null
  pricesIncludeTax: boolean
  interState: boolean
  purchaseOrderId: string | null
  purchaseOrderNumber: string | null
  notes: string | null
  lines: PurchaseLine[]
  subtotal: number
  discountTotal: number
  taxableTotal: number
  taxTotal: number
  grandTotal: number
  totalQuantity: number
  totalFreeQuantity: number
  postedAt: string | null
  attachmentCount: number
  duplicateOf: DuplicateInvoice | null
}

export type SavePurchaseInvoice = {
  supplierId: string
  supplierInvoiceNumber: string
  supplierInvoiceDate: string
  date?: string
  branchId?: string
  pricesIncludeTax: boolean
  purchaseOrderId?: string | null
  notes?: string
  lines: PurchaseLineInput[]
}

export type PurchaseInvoiceListItem = {
  id: string
  number: string
  status: DocumentStatus
  date: string
  supplierName: string
  supplierInvoiceNumber: string
  branchName: string
  lineCount: number
  grandTotal: number
}

export type PurchaseOrder = {
  id: string
  number: string
  status: PurchaseOrderStatus
  branchId: string
  branchName: string
  supplier: SupplierRef
  date: string
  expectedDate: string | null
  pricesIncludeTax: boolean
  notes: string | null
  lines: PurchaseLine[]
  taxableTotal: number
  taxTotal: number
  grandTotal: number
}

export type PurchaseOrderListItem = {
  id: string
  number: string
  status: PurchaseOrderStatus
  date: string
  supplierName: string
  lineCount: number
  grandTotal: number
  openQuantity: number
}

export type PurchaseReturn = {
  id: string
  number: string
  status: DocumentStatus
  branchId: string
  branchName: string
  supplier: SupplierRef
  date: string
  purchaseInvoiceId: string | null
  purchaseInvoiceNumber: string | null
  pricesIncludeTax: boolean
  reason: string | null
  notes: string | null
  lines: PurchaseLine[]
  taxableTotal: number
  taxTotal: number
  grandTotal: number
  postedAt: string | null
  negativeStockItems: string[]
}

export type PurchaseReturnListItem = { id: string; number: string; status: DocumentStatus; date: string; supplierName: string; grandTotal: number }

export type StockDocLine = {
  itemId: string
  itemCode: string
  itemName: string
  unit: string
  factor: number
  quantity: number
  unitCost: number | null
  value: number
  available: number
}

export type Transfer = {
  id: string
  number: string
  status: DocumentStatus
  fromBranchId: string
  fromBranchName: string
  toBranchId: string
  toBranchName: string
  date: string
  notes: string | null
  lines: StockDocLine[]
  totalValue: number
  postedAt: string | null
  negativeStockItems: string[]
}

export type Adjustment = {
  id: string
  number: string
  status: DocumentStatus
  branchId: string
  branchName: string
  date: string
  reason: AdjustmentReason
  notes: string | null
  lines: StockDocLine[]
  totalValue: number
  postedAt: string | null
  negativeStockItems: string[]
}

export type StockDocListItem = { id: string; number: string; status: DocumentStatus; date: string; description: string; lineCount: number; totalValue: number }

export type Attachment = { id: string; fileName: string; contentType: string; size: number; createdAt: string }

export type StockOnHandRow = {
  itemId: string
  code: string
  name: string
  category: string | null
  branchName: string
  unit: string
  quantity: number
  averageCost: number
  value: number
  reorderLevel: number
  state: StockState
}

export type ValuationRow = { category: string; items: number; quantity: number; value: number }

export type MovementRow = {
  date: string
  itemCode: string
  itemName: string
  branchName: string
  type: string
  reference: string | null
  quantity: number
  unitCost: number
  value: number
  balanceQuantity: number
  wentNegative: boolean
}

export type PurchaseRegisterRow = {
  date: string
  number: string
  supplierName: string
  supplierTaxNumber: string | null
  supplierInvoiceNumber: string
  branchName: string
  taxableTotal: number
  taxTotal: number
  grandTotal: number
}

export type ReportKind = 'stock-on-hand' | 'valuation' | 'movement' | 'low-stock' | 'purchase-register' | 'sales-register'
export type ReportFilters = { branchId?: string; categoryId?: string; itemId?: string; from?: string; to?: string; search?: string }

// ---- Keys and helpers ------------------------------------------------------------------------------------------------

const useCompanyId = () => useSession()?.companyId ?? null

export const inventoryKeys = {
  all: (c: string | null) => ['inventory', c] as const,
  items: (c: string | null, f: ItemFilters) => ['inventory', c, 'items', f] as const,
  item: (c: string | null, id: string) => ['inventory', c, 'item', id] as const,
  search: (c: string | null, q: string, branch: string | null, stockOnly: boolean) => ['inventory', c, 'search', q, branch, stockOnly] as const,
  units: ['reference', 'inventory-units'] as const,
  categories: (c: string | null) => ['inventory', c, 'categories'] as const,
  brands: (c: string | null) => ['inventory', c, 'brands'] as const,
  suppliers: (c: string | null, search: string) => ['inventory', c, 'suppliers', search] as const,
  invoices: (c: string | null, params: string) => ['inventory', c, 'purchase-invoices', params] as const,
  invoice: (c: string | null, id: string) => ['inventory', c, 'purchase-invoice', id] as const,
  orders: (c: string | null, params: string) => ['inventory', c, 'purchase-orders', params] as const,
  order: (c: string | null, id: string) => ['inventory', c, 'purchase-order', id] as const,
  returns: (c: string | null) => ['inventory', c, 'purchase-returns'] as const,
  return: (c: string | null, id: string) => ['inventory', c, 'purchase-return', id] as const,
  transfers: (c: string | null) => ['inventory', c, 'transfers'] as const,
  transfer: (c: string | null, id: string) => ['inventory', c, 'transfer', id] as const,
  adjustments: (c: string | null) => ['inventory', c, 'adjustments'] as const,
  adjustment: (c: string | null, id: string) => ['inventory', c, 'adjustment', id] as const,
  attachments: (c: string | null, type: string, id: string) => ['inventory', c, 'attachments', type, id] as const,
  report: (c: string | null, kind: ReportKind, f: ReportFilters) => ['inventory', c, 'report', kind, f] as const,
}

const qs = (params: Record<string, string | number | boolean | null | undefined>) => {
  const search = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) if (v !== undefined && v !== null && v !== '') search.set(k, String(v))
  const s = search.toString()
  return s ? `?${s}` : ''
}

/** Any change to inventory data: refetch everything inventory (lists, stock, reports) for this company. */
function useInvalidateInventory() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return () => queryClient.invalidateQueries({ queryKey: inventoryKeys.all(companyId) })
}

// ---- Items ----------------------------------------------------------------------------------------------------------

export const ITEM_PAGE_SIZE = 20

export function useItems(f: ItemFilters, branchId?: string | null) {
  const companyId = useCompanyId()
  return useQuery({
    queryKey: [...inventoryKeys.items(companyId, f), branchId ?? null],
    queryFn: () =>
      api.get<ItemPage>(
        `/inventory/items${qs({ search: f.search, categoryId: f.categoryId, type: f.type, stock: f.stock, active: f.active, branchId, page: f.page, pageSize: ITEM_PAGE_SIZE })}`,
      ),
    enabled: !!companyId,
    placeholderData: keepPreviousData,
  })
}

export function useItem(id: string | undefined) {
  const companyId = useCompanyId()
  return useQuery({ queryKey: inventoryKeys.item(companyId, id ?? ''), queryFn: () => api.get<Item>(`/inventory/items/${id}`), enabled: !!companyId && !!id })
}

export function useItemSearch(q: string, branchId: string | null, stockOnly: boolean, enabled = true) {
  const companyId = useCompanyId()
  return useQuery({
    queryKey: inventoryKeys.search(companyId, q, branchId, stockOnly),
    queryFn: () => api.get<ItemPick[]>(`/inventory/items/search${qs({ q, branchId, stockOnly })}`),
    enabled: !!companyId && enabled,
    placeholderData: keepPreviousData,
  })
}

export const lookupBarcode = (barcode: string, branchId: string | null) => api.get<ItemPick>(`/inventory/items/lookup${qs({ barcode, branchId })}`)

export function useUnits() {
  const companyId = useCompanyId()
  return useQuery({ queryKey: inventoryKeys.units, queryFn: () => api.get<string[]>('/inventory/items/units'), enabled: !!companyId, staleTime: Infinity })
}

export function useSaveItem() {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: ({ id, ...body }: SaveItem & { id?: string }) => (id ? api.put<Item>(`/inventory/items/${id}`, body) : api.post<Item>('/inventory/items', body)),
    onSuccess: invalidate,
  })
}

export function useDeleteItem() {
  const invalidate = useInvalidateInventory()
  return useMutation({ mutationFn: (id: string) => api.delete<void>(`/inventory/items/${id}`), onSuccess: invalidate })
}

export function useItemImage() {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: ({ id, file }: { id: string; file: File | null }) =>
      file ? api.upload<Item>(`/inventory/items/${id}/image`, file) : api.delete<Item>(`/inventory/items/${id}/image`),
    onSuccess: invalidate,
  })
}

// ---- Categories & brands ----------------------------------------------------------------------------------------------

export function useCategories() {
  const companyId = useCompanyId()
  return useQuery({ queryKey: inventoryKeys.categories(companyId), queryFn: () => api.get<Category[]>('/inventory/categories'), enabled: !!companyId })
}

export function useBrands() {
  const companyId = useCompanyId()
  return useQuery({ queryKey: inventoryKeys.brands(companyId), queryFn: () => api.get<Brand[]>('/inventory/brands'), enabled: !!companyId })
}

export function useSaveMaster(kind: 'categories' | 'brands') {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: ({ id, ...body }: { id?: string; name: string; nameAr?: string }) =>
      id ? api.put<Category | Brand>(`/inventory/${kind}/${id}`, body) : api.post<Category | Brand>(`/inventory/${kind}`, body),
    onSuccess: invalidate,
  })
}

export function useDeleteMaster(kind: 'categories' | 'brands') {
  const invalidate = useInvalidateInventory()
  return useMutation({ mutationFn: (id: string) => api.delete<void>(`/inventory/${kind}/${id}`), onSuccess: invalidate })
}

// ---- Suppliers ------------------------------------------------------------------------------------------------------

export function useSuppliers(search = '', enabled = true) {
  const companyId = useCompanyId()
  return useQuery({
    queryKey: inventoryKeys.suppliers(companyId, search),
    queryFn: () => api.get<Supplier[]>(`/inventory/suppliers${qs({ search })}`),
    enabled: !!companyId && enabled,
    placeholderData: keepPreviousData,
  })
}

export function useSaveSupplier() {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: ({ id, ...body }: SaveSupplier & { id?: string }) =>
      id ? api.put<Supplier>(`/inventory/suppliers/${id}`, body) : api.post<Supplier>('/inventory/suppliers', body),
    onSuccess: invalidate,
  })
}

export function useDeleteSupplier() {
  const invalidate = useInvalidateInventory()
  return useMutation({ mutationFn: (id: string) => api.delete<void>(`/inventory/suppliers/${id}`), onSuccess: invalidate })
}

// ---- Purchase invoices ----------------------------------------------------------------------------------------------

export function usePurchaseInvoices(params: { search?: string; status?: DocumentStatus | ''; page: number; supplierId?: string }, enabled = true) {
  const companyId = useCompanyId()
  const query = qs({ search: params.search, status: params.status, supplierId: params.supplierId, page: params.page, pageSize: 25 })
  return useQuery({
    queryKey: inventoryKeys.invoices(companyId, query),
    queryFn: () => api.get<{ items: PurchaseInvoiceListItem[]; total: number; page: number; pageSize: number }>(`/inventory/purchase-invoices${query}`),
    enabled: !!companyId && enabled,
    placeholderData: keepPreviousData,
  })
}

export function usePurchaseInvoice(id: string | undefined) {
  const companyId = useCompanyId()
  return useQuery({
    queryKey: inventoryKeys.invoice(companyId, id ?? ''),
    queryFn: () => api.get<PurchaseInvoice>(`/inventory/purchase-invoices/${id}`),
    enabled: !!companyId && !!id,
  })
}

export function useSavePurchaseInvoice() {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: ({ id, ...body }: SavePurchaseInvoice & { id?: string }) =>
      id ? api.put<PurchaseInvoice>(`/inventory/purchase-invoices/${id}`, body) : api.post<PurchaseInvoice>('/inventory/purchase-invoices', body),
    onSuccess: invalidate,
  })
}

export function usePostPurchaseInvoice() {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: ({ id, confirmDuplicate }: { id: string; confirmDuplicate?: boolean }) =>
      api.post<PurchaseInvoice>(`/inventory/purchase-invoices/${id}/post`, { confirmDuplicate: !!confirmDuplicate }),
    onSuccess: invalidate,
  })
}

export function useDeletePurchaseInvoice() {
  const invalidate = useInvalidateInventory()
  return useMutation({ mutationFn: (id: string) => api.delete<void>(`/inventory/purchase-invoices/${id}`), onSuccess: invalidate })
}

export const checkDuplicateInvoice = (supplierId: string, supplierInvoiceNumber: string, exceptId?: string) =>
  api.get<{ duplicate: DuplicateInvoice | null }>(`/inventory/purchase-invoices/duplicate-check${qs({ supplierId, supplierInvoiceNumber, exceptId })}`)

// ---- Purchase orders --------------------------------------------------------------------------------------------------

export function usePurchaseOrders(params: { supplierId?: string; openOnly?: boolean } = {}, enabled = true) {
  const companyId = useCompanyId()
  const query = qs({ supplierId: params.supplierId, openOnly: params.openOnly })
  return useQuery({
    queryKey: inventoryKeys.orders(companyId, query),
    queryFn: () => api.get<PurchaseOrderListItem[]>(`/inventory/purchase-orders${query}`),
    enabled: !!companyId && enabled,
  })
}

export function usePurchaseOrder(id: string | undefined) {
  const companyId = useCompanyId()
  return useQuery({
    queryKey: inventoryKeys.order(companyId, id ?? ''),
    queryFn: () => api.get<PurchaseOrder>(`/inventory/purchase-orders/${id}`),
    enabled: !!companyId && !!id,
  })
}

export function useSavePurchaseOrder() {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: ({ id, ...body }: { id?: string; supplierId: string; date?: string; expectedDate?: string | null; pricesIncludeTax: boolean; notes?: string; lines: PurchaseLineInput[] }) =>
      id ? api.put<PurchaseOrder>(`/inventory/purchase-orders/${id}`, body) : api.post<PurchaseOrder>('/inventory/purchase-orders', body),
    onSuccess: invalidate,
  })
}

export function useSetOrderStatus() {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: ({ id, status }: { id: string; status: PurchaseOrderStatus }) => api.post<PurchaseOrder>(`/inventory/purchase-orders/${id}/status`, { status }),
    onSuccess: invalidate,
  })
}

/** An open order line with what the line grid shows (from /purchase-orders/{id}/open-lines). */
export type OrderLineForImport = {
  purchaseOrderLineId: string
  itemId: string
  itemCode: string
  itemName: string
  baseUnit: string
  units: ItemUnit[]
  available: number
  unit: string
  quantity: number
  rate: number
  discountKind: DiscountKind | null
  discountValue: number
  taxRate: number
}

export const openOrderLines = (id: string) => api.get<OrderLineForImport[]>(`/inventory/purchase-orders/${id}/open-lines`)

// ---- Purchase returns -------------------------------------------------------------------------------------------------

export function usePurchaseReturns() {
  const companyId = useCompanyId()
  return useQuery({ queryKey: inventoryKeys.returns(companyId), queryFn: () => api.get<PurchaseReturnListItem[]>('/inventory/purchase-returns'), enabled: !!companyId })
}

export function usePurchaseReturn(id: string | undefined) {
  const companyId = useCompanyId()
  return useQuery({
    queryKey: inventoryKeys.return(companyId, id ?? ''),
    queryFn: () => api.get<PurchaseReturn>(`/inventory/purchase-returns/${id}`),
    enabled: !!companyId && !!id,
  })
}

export function useSavePurchaseReturn() {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: ({ id, ...body }: { id?: string; supplierId: string; purchaseInvoiceId?: string | null; date?: string; pricesIncludeTax: boolean; reason?: string; lines: PurchaseLineInput[] }) =>
      id ? api.put<PurchaseReturn>(`/inventory/purchase-returns/${id}`, body) : api.post<PurchaseReturn>('/inventory/purchase-returns', body),
    onSuccess: invalidate,
  })
}

export function usePostPurchaseReturn() {
  const invalidate = useInvalidateInventory()
  return useMutation({ mutationFn: (id: string) => api.post<PurchaseReturn>(`/inventory/purchase-returns/${id}/post`, {}), onSuccess: invalidate })
}

// ---- Transfers, adjustments, opening stock -------------------------------------------------------------------------------

export function useTransfers() {
  const companyId = useCompanyId()
  return useQuery({ queryKey: inventoryKeys.transfers(companyId), queryFn: () => api.get<StockDocListItem[]>('/inventory/transfers'), enabled: !!companyId })
}

export function useTransfer(id: string | undefined) {
  const companyId = useCompanyId()
  return useQuery({ queryKey: inventoryKeys.transfer(companyId, id ?? ''), queryFn: () => api.get<Transfer>(`/inventory/transfers/${id}`), enabled: !!companyId && !!id })
}

export function useSaveTransfer() {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: ({ id, ...body }: { id?: string; fromBranchId: string; toBranchId: string; date?: string; notes?: string; lines: { itemId: string; quantity: number; unit?: string }[] }) =>
      id ? api.put<Transfer>(`/inventory/transfers/${id}`, body) : api.post<Transfer>('/inventory/transfers', body),
    onSuccess: invalidate,
  })
}

export function usePostTransfer() {
  const invalidate = useInvalidateInventory()
  return useMutation({ mutationFn: (id: string) => api.post<Transfer>(`/inventory/transfers/${id}/post`, {}), onSuccess: invalidate })
}

export function useAdjustments() {
  const companyId = useCompanyId()
  return useQuery({ queryKey: inventoryKeys.adjustments(companyId), queryFn: () => api.get<StockDocListItem[]>('/inventory/adjustments'), enabled: !!companyId })
}

export function useAdjustment(id: string | undefined) {
  const companyId = useCompanyId()
  return useQuery({ queryKey: inventoryKeys.adjustment(companyId, id ?? ''), queryFn: () => api.get<Adjustment>(`/inventory/adjustments/${id}`), enabled: !!companyId && !!id })
}

export function useSaveAdjustment() {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: ({ id, ...body }: { id?: string; branchId?: string; reason: AdjustmentReason; date?: string; notes?: string; lines: { itemId: string; quantityChange: number; unitCost?: number | null }[] }) =>
      id ? api.put<Adjustment>(`/inventory/adjustments/${id}`, body) : api.post<Adjustment>('/inventory/adjustments', body),
    onSuccess: invalidate,
  })
}

export function usePostAdjustment() {
  const invalidate = useInvalidateInventory()
  return useMutation({ mutationFn: (id: string) => api.post<Adjustment>(`/inventory/adjustments/${id}/post`, {}), onSuccess: invalidate })
}

export function useOpeningStock() {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: (body: { branchId?: string; lines: { itemId?: string; itemCode?: string; quantity: number; unitCost: number }[] }) =>
      api.post<{ lines: number; value: number }>('/inventory/opening-stock', body),
    onSuccess: invalidate,
  })
}

// ---- Attachments ----------------------------------------------------------------------------------------------------

export function useAttachments(documentType: string, documentId: string | undefined) {
  const companyId = useCompanyId()
  return useQuery({
    queryKey: inventoryKeys.attachments(companyId, documentType, documentId ?? ''),
    queryFn: () => api.get<Attachment[]>(`/inventory/attachments/${documentType}/${documentId}`),
    enabled: !!companyId && !!documentId,
  })
}

export function useAttachmentMutations(documentType: string, documentId: string | undefined) {
  const invalidate = useInvalidateInventory()
  return {
    upload: useMutation({
      mutationFn: (file: File) => api.upload<Attachment>(`/inventory/attachments/${documentType}/${documentId}`, file),
      onSuccess: invalidate,
    }),
    remove: useMutation({ mutationFn: (id: string) => api.delete<void>(`/inventory/attachments/${id}`), onSuccess: invalidate }),
  }
}

/** Downloads through the API (the request carries the session) and opens the browser's save. */
export async function downloadFile(path: string, fileName: string) {
  const blob = await api.blob(path)
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = fileName
  a.click()
  setTimeout(() => URL.revokeObjectURL(url), 10_000)
}

// ---- Reports --------------------------------------------------------------------------------------------------------

export function useReport<T>(kind: ReportKind, f: ReportFilters) {
  const companyId = useCompanyId()
  return useQuery({
    queryKey: inventoryKeys.report(companyId, kind, f),
    queryFn: () => api.get<T[]>(`/inventory/reports/${kind}${qs(f)}`),
    enabled: !!companyId,
    placeholderData: keepPreviousData,
  })
}

export const reportCsvPath = (kind: ReportKind, f: ReportFilters) => `/inventory/reports/${kind}${qs({ ...f, format: 'csv' })}`

// ---- Sales invoices (Phase 4B) -----------------------------------------------------------------------------------------

export type SalesLineInput = { itemId: string; unit?: string; quantity: number; rate?: number; discount?: Discount | null; taxRate?: number | null }

export type SalesLine = {
  id: string
  lineNo: number
  itemId: string
  itemCode: string
  itemName: string
  itemNameAr: string | null
  hsnSac: string | null
  unit: string
  factor: number
  quantity: number
  rate: number
  discountKind: DiscountKind | null
  discountValue: number
  taxRate: number
  gross: number
  discountAmount: number
  billDiscountShare: number
  taxable: number
  taxAmount: number
  total: number
  unitCost: number
  /** In the base unit, at the invoice's branch. */
  available: number
  baseUnit: string
}

export type SalesPayment = { paymentMethodId: string; methodName: string; methodKind: string; amount: number; reference: string | null }

export type SalesTaxSummary = { rate: number; taxable: number; cgst: number; sgst: number; igst: number; vat: number; tax: number }

export type SalesInvoice = {
  id: string
  number: string
  status: DocumentStatus
  branchId: string
  branchName: string
  date: string
  customerId: string | null
  customerName: string
  customerPhone: string | null
  customerTaxNumber: string | null
  customerStateCode: string | null
  pricesIncludeTax: boolean
  interState: boolean
  billDiscountKind: DiscountKind | null
  billDiscountValue: number
  notes: string | null
  lines: SalesLine[]
  payments: SalesPayment[]
  taxSummary: SalesTaxSummary[]
  subtotal: number
  lineDiscountTotal: number
  billDiscountTotal: number
  taxableTotal: number
  taxTotal: number
  grandTotal: number
  amountPaid: number
  balanceDue: number
  costTotal: number
  postedAt: string | null
  negativeStockItems: string[]
}

export type SaveSalesInvoice = {
  customerId?: string | null
  customerName?: string
  date?: string
  branchId?: string
  pricesIncludeTax?: boolean
  billDiscount?: Discount | null
  notes?: string
  lines: SalesLineInput[]
}

export type SalesInvoiceListItem = {
  id: string
  number: string
  status: DocumentStatus
  date: string
  customerName: string
  branchName: string
  grandTotal: number
  balanceDue: number
}

export type SalesRegisterRow = {
  date: string
  number: string
  customerName: string
  customerTaxNumber: string | null
  branchName: string
  taxableTotal: number
  taxTotal: number
  grandTotal: number
  amountPaid: number
  balanceDue: number
  costTotal: number
}

export function useSalesInvoices(params: { search?: string; status?: DocumentStatus | ''; page: number }) {
  const companyId = useCompanyId()
  const query = qs({ search: params.search, status: params.status, page: params.page, pageSize: 25 })
  return useQuery({
    queryKey: ['inventory', companyId, 'sales-invoices', query],
    queryFn: () => api.get<{ items: SalesInvoiceListItem[]; total: number; page: number; pageSize: number }>(`/inventory/sales-invoices${query}`),
    enabled: !!companyId,
    placeholderData: keepPreviousData,
  })
}

export function useSalesInvoice(id: string | undefined) {
  const companyId = useCompanyId()
  return useQuery({
    queryKey: ['inventory', companyId, 'sales-invoice', id ?? ''],
    queryFn: () => api.get<SalesInvoice>(`/inventory/sales-invoices/${id}`),
    enabled: !!companyId && !!id,
  })
}

export function useSaveSalesInvoice() {
  const invalidate = useInvalidateInventory()
  return useMutation({
    mutationFn: ({ id, ...body }: SaveSalesInvoice & { id?: string }) =>
      id ? api.put<SalesInvoice>(`/inventory/sales-invoices/${id}`, body) : api.post<SalesInvoice>('/inventory/sales-invoices', body),
    onSuccess: invalidate,
  })
}

export function usePostSalesInvoice() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: ({ id, payments }: { id: string; payments: { paymentMethodId: string; amount: number; reference?: string }[] }) =>
      api.post<SalesInvoice>(`/inventory/sales-invoices/${id}/post`, { payments }),
    // Stock and the customer's balance change too.
    onSuccess: () => Promise.all([
      queryClient.invalidateQueries({ queryKey: inventoryKeys.all(companyId) }),
      queryClient.invalidateQueries({ queryKey: ['customers', companyId] }),
    ]),
  })
}

export function useDeleteSalesInvoice() {
  const invalidate = useInvalidateInventory()
  return useMutation({ mutationFn: (id: string) => api.delete<void>(`/inventory/sales-invoices/${id}`), onSuccess: invalidate })
}
