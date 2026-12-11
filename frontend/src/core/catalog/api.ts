// Product Master data over /api/inventory/items: the paged list with its summary cards, the full product for editing,
// save (opening stock on create, a typed brand created when new), delete, image upload, CSV import, and the pickers.
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/shared/api/client'
import { useSession } from '@/shared/api/session'

export const PAGE_SIZE = 50

export type StockState = 'InStock' | 'Low' | 'Out' | 'NotTracked'
export type ProductListItem = {
  id: string; code: string; name: string; nameAr: string | null; categoryName: string | null; barcode: string | null; baseUnit: string
  sellingPrice: number; purchasePrice: number; quantity: number; reorderLevel: number; imageUrl: string | null; isActive: boolean; stockState: StockState
}
export type ProductSummary = { totalItems: number; lowStock: number; outOfStock: number; inventoryValue: number }
export type ProductPage = { items: ProductListItem[]; total: number; page: number; pageSize: number; summary: ProductSummary }
export type Product = {
  id: string; code: string; name: string; nameAr: string | null; type: string; categoryId: string | null; brandId: string | null; brandName: string | null
  baseUnit: string; purchasePrice: number; sellingPrice: number; taxRate: number | null; hsnSac: string | null; reorderLevel: number; imageUrl: string | null
  location: string | null; description: string | null; isActive: boolean; barcodes: { barcode: string; unit: string | null }[]
  units: { unit: string; factor: number; sellingPrice: number | null }[]; totalQuantity: number
}
export type SaveProduct = {
  name: string; code?: string; nameAr?: string; type: string; categoryId: string | null; brandId: string | null; baseUnit: string; purchasePrice: number
  sellingPrice: number; taxRate: number | null; hsnSac?: string | null; reorderLevel: number; location?: string; description?: string; isActive: boolean
  barcodes: { barcode: string; unit: string | null }[]; units: { unit: string; factor: number; sellingPrice: number | null }[]
  openingStock?: { quantity: number; unitCost: number } | null
}
export type Category = { id: string; name: string; isActive: boolean }
export type Brand = { id: string; name: string }
export type ImportRow = {
  name: string; code?: string; barcode?: string; categoryName?: string; brandName?: string; unit?: string; sellingPrice: number; purchasePrice: number
  taxRate?: number | null; reorderLevel: number; openingStock: number; location?: string; description?: string; isActive: boolean
}
export type ImportResult = { created: number; errors: { row: number; field: string; message: string }[] }

const useCompanyId = () => useSession()?.companyId ?? null
const keys = {
  all: (c: string | null) => ['inventory', c] as const,
  page: (c: string | null, search: string, page: number) => ['inventory', c, 'products', search, page] as const,
}
const listUrl = (search: string, page: number, pageSize = PAGE_SIZE) => {
  const p = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
  if (search) p.set('search', search)
  return `/inventory/items?${p}`
}

export function useProductPage(search: string, page: number) {
  const companyId = useCompanyId()
  return useQuery({ queryKey: keys.page(companyId, search, page), queryFn: () => api.get<ProductPage>(listUrl(search, page)), enabled: !!companyId, placeholderData: keepPreviousData })
}

export async function getAllProducts(search: string): Promise<ProductListItem[]> {
  const all: ProductListItem[] = []
  for (let page = 1; ; page++) {
    const result = await api.get<ProductPage>(listUrl(search, page, 100))
    all.push(...result.items)
    if (all.length >= result.total || result.items.length === 0) return all
  }
}

export const getProduct = (id: string) => api.get<Product>(`/inventory/items/${id}`)

export function usePickers() {
  const companyId = useCompanyId()
  const categories = useQuery({ queryKey: ['inventory', companyId, 'categories'], queryFn: () => api.get<Category[]>('/inventory/categories'), enabled: !!companyId })
  const brands = useQuery({ queryKey: ['inventory', companyId, 'brands'], queryFn: () => api.get<Brand[]>('/inventory/brands'), enabled: !!companyId })
  const units = useQuery({ queryKey: ['inventory', 'units'], queryFn: () => api.get<string[]>('/inventory/items/units'), staleTime: Infinity })
  const tax = useQuery({ queryKey: ['settings', companyId, 'tax'], queryFn: () => api.get<{ defaultTaxRate: number; taxMode: string }>('/settings/tax'), enabled: !!companyId })
  return { categories, brands, units, tax }
}

export function useSaveProduct() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: async ({ id, body, brandName, image }: { id: string | null; body: SaveProduct; brandName: string; image: File | null }) => {
      // A brand typed that does not exist yet is created first.
      if (brandName && !body.brandId) {
        const brands = await api.get<Brand[]>('/inventory/brands')
        body.brandId = brands.find((b) => b.name.toLowerCase() === brandName.toLowerCase())?.id ?? (await api.post<Brand>('/inventory/brands', { name: brandName })).id
      }
      const saved = id ? await api.put<Product>(`/inventory/items/${id}`, body) : await api.post<Product>('/inventory/items', body)
      return image ? api.upload<Product>(`/inventory/items/${saved.id}/image`, image) : saved
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all(companyId) }),
  })
}

export function useDeleteProduct() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({ mutationFn: (id: string) => api.delete<void>(`/inventory/items/${id}`), onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all(companyId) }) })
}

export function useImportProducts() {
  const queryClient = useQueryClient()
  const companyId = useCompanyId()
  return useMutation({
    mutationFn: (rows: ImportRow[]) => api.post<ImportResult>('/inventory/items/import', { rows }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all(companyId) }),
  })
}
