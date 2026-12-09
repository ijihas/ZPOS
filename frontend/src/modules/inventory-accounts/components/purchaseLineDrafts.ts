// Purchase document lines while editing: building them from products, saved lines and order imports, the request
// shape, and the estimate (same order of work as the server's tax engine).
import type { DiscountKind, ItemPick, ItemUnit, OrderLineForImport, PurchaseLine, PurchaseLineInput } from '../api'

/** A line being edited: the request fields plus what the grid needs to show. */
export type LineDraft = {
  key: string
  itemId: string
  code: string
  name: string
  baseUnit: string
  units: ItemUnit[]
  available: number
  unit: string
  quantity: string
  freeQuantity: string
  rate: string
  discountKind: DiscountKind
  discountValue: string
  taxRate: string
  purchaseOrderLineId: string | null
}

let keySeed = 0
const nextKey = () => `l${++keySeed}`

/** Which price a new line starts at: the purchase price (purchase documents) or the selling price (sales). */
export type PriceBasis = 'purchase' | 'selling'

/** The selling price of one unit: the unit's own price for an alternate unit, else the base price × factor (as the server). */
export function sellingRate(item: Pick<ItemPick, 'baseUnit' | 'sellingPrice' | 'units'>, unit: string) {
  if (unit === item.baseUnit) return item.sellingPrice
  const u = item.units.find((x) => x.unit === unit)
  return u?.sellingPrice ?? item.sellingPrice * (u?.factor ?? 1)
}

export function lineFromPick(item: ItemPick, defaultRate: number, taxed: boolean, unit?: string | null, price: PriceBasis = 'purchase'): LineDraft {
  const u = unit ?? item.matchedUnit ?? item.baseUnit
  const factor = u === item.baseUnit ? 1 : (item.units.find((x) => x.unit === u)?.factor ?? 1)
  const rate = price === 'selling' ? sellingRate(item, u) : item.purchasePrice * factor
  return {
    key: nextKey(),
    itemId: item.id,
    code: item.code,
    name: item.name,
    baseUnit: item.baseUnit,
    units: item.units,
    available: item.available,
    unit: u,
    quantity: '1',
    freeQuantity: '',
    rate: String(Math.round(rate * 10000) / 10000),
    discountKind: 'Percent',
    discountValue: '',
    taxRate: taxed ? String(item.taxRate ?? defaultRate) : '0',
    purchaseOrderLineId: null,
  }
}

export function lineFromSaved(l: PurchaseLine, item?: { baseUnit: string; units: ItemUnit[]; available: number }): LineDraft {
  return {
    key: nextKey(),
    itemId: l.itemId,
    code: l.itemCode,
    name: l.itemName,
    baseUnit: item?.baseUnit ?? l.unit,
    units: item?.units ?? (l.factor !== 1 ? [{ unit: l.unit, factor: l.factor, sellingPrice: null }] : []),
    available: item?.available ?? 0,
    unit: l.unit,
    quantity: String(l.quantity),
    freeQuantity: l.freeQuantity ? String(l.freeQuantity) : '',
    rate: String(l.rate),
    discountKind: l.discountKind ?? 'Percent',
    discountValue: l.discountValue ? String(l.discountValue) : '',
    taxRate: String(l.taxRate),
    purchaseOrderLineId: l.purchaseOrderLineId,
  }
}

export function lineFromImport(l: OrderLineForImport): LineDraft {
  return {
    key: nextKey(),
    itemId: l.itemId,
    code: l.itemCode,
    name: l.itemName,
    baseUnit: l.baseUnit,
    units: l.units,
    available: l.available,
    unit: l.unit,
    quantity: String(l.quantity),
    freeQuantity: '',
    rate: String(l.rate),
    discountKind: l.discountKind ?? 'Percent',
    discountValue: l.discountValue ? String(l.discountValue) : '',
    taxRate: String(l.taxRate),
    purchaseOrderLineId: l.purchaseOrderLineId,
  }
}

export const toInput = (l: LineDraft): PurchaseLineInput => ({
  itemId: l.itemId,
  unit: l.unit,
  quantity: Number(l.quantity || 0),
  freeQuantity: Number(l.freeQuantity || 0),
  rate: Number(l.rate || 0),
  discount: Number(l.discountValue) > 0 ? { kind: l.discountKind, value: Number(l.discountValue) } : null,
  taxRate: Number(l.taxRate || 0),
  purchaseOrderLineId: l.purchaseOrderLineId,
})

const r2 = (v: number) => Math.round((v + Number.EPSILON) * 100) / 100

/** Same order of work as the server's tax engine: gross → discount → taxable / tax (inclusive or exclusive). */
export function estimate(l: LineDraft, inclusive: boolean) {
  const gross = r2(Number(l.quantity || 0) * Number(l.rate || 0))
  const dv = Number(l.discountValue || 0)
  const discount = Math.min(gross, l.discountKind === 'Percent' ? r2((gross * dv) / 100) : r2(dv))
  const net = gross - discount
  const rate = Number(l.taxRate || 0)
  const taxable = inclusive && rate > 0 ? r2((net * 100) / (100 + rate)) : net
  const tax = inclusive ? r2(net - taxable) : r2((net * rate) / 100)
  return { gross, discount, taxable, tax, total: r2(taxable + tax) }
}

export function totals(lines: LineDraft[], inclusive: boolean) {
  return lines.reduce(
    (acc, l) => {
      const e = estimate(l, inclusive)
      return {
        subtotal: acc.subtotal + e.gross,
        discount: acc.discount + e.discount,
        taxable: acc.taxable + e.taxable,
        tax: acc.tax + e.tax,
        total: acc.total + e.total,
        quantity: acc.quantity + Number(l.quantity || 0),
        free: acc.free + Number(l.freeQuantity || 0),
      }
    },
    { subtotal: 0, discount: 0, taxable: 0, tax: 0, total: 0, quantity: 0, free: 0 },
  )
}

