// Sales invoice lines while editing: built from saved lines, the request shape, and the totals estimate with the bill
// discount shared across lines in proportion to their net amount (same order of work as the server's tax engine).
import type { DiscountKind, SalesLine, SalesLineInput } from '../api'
import type { LineDraft } from './purchaseLineDrafts'

let keySeed = 0

export function lineFromSales(l: SalesLine): LineDraft {
  return {
    key: `s${++keySeed}`,
    itemId: l.itemId,
    code: l.itemCode,
    name: l.itemName,
    baseUnit: l.baseUnit,
    units: l.factor !== 1 ? [{ unit: l.unit, factor: l.factor, sellingPrice: null }] : [],
    available: l.available,
    unit: l.unit,
    quantity: String(l.quantity),
    freeQuantity: '',
    rate: String(l.rate),
    discountKind: l.discountKind ?? 'Percent',
    discountValue: l.discountValue ? String(l.discountValue) : '',
    taxRate: String(l.taxRate),
    purchaseOrderLineId: null,
  }
}

export const toSalesInput = (l: LineDraft): SalesLineInput => ({
  itemId: l.itemId,
  unit: l.unit,
  quantity: Number(l.quantity || 0),
  rate: Number(l.rate || 0),
  discount: Number(l.discountValue) > 0 ? { kind: l.discountKind, value: Number(l.discountValue) } : null,
  taxRate: Number(l.taxRate || 0),
})

const r2 = (v: number) => Math.round((v + Number.EPSILON) * 100) / 100

export type BillDiscountDraft = { kind: DiscountKind; value: string }

/** Estimated invoice totals: gross → line discount → bill discount share → tax (inclusive or exclusive). */
export function salesTotals(lines: LineDraft[], inclusive: boolean, bill: BillDiscountDraft) {
  const nets = lines.map((l) => {
    const gross = r2(Number(l.quantity || 0) * Number(l.rate || 0))
    const dv = Number(l.discountValue || 0)
    const discount = Math.min(gross, l.discountKind === 'Percent' ? r2((gross * dv) / 100) : r2(dv))
    return { gross, discount, net: gross - discount, rate: Number(l.taxRate || 0) }
  })
  const netTotal = nets.reduce((s, x) => s + x.net, 0)
  const bv = Number(bill.value || 0)
  const billDiscount = Math.min(netTotal, bill.kind === 'Percent' ? r2((netTotal * bv) / 100) : r2(bv))
  let given = 0
  const lastWeighted = nets.map((x) => x.net > 0).lastIndexOf(true)
  const result = { subtotal: 0, lineDiscount: 0, billDiscount, taxable: 0, tax: 0, total: 0, quantity: 0 }
  nets.forEach((x, i) => {
    let share = netTotal > 0 && x.net > 0 ? r2((billDiscount * x.net) / netTotal) : 0
    if (i === lastWeighted) share = r2(billDiscount - given)
    given += share
    const amount = x.net - share
    const taxable = inclusive && x.rate > 0 ? r2((amount * 100) / (100 + x.rate)) : amount
    const tax = inclusive ? r2(amount - taxable) : r2((amount * x.rate) / 100)
    result.subtotal += x.gross
    result.lineDiscount += x.discount
    result.taxable += taxable
    result.tax += tax
    result.total += taxable + tax
    result.quantity += Number(lines[i].quantity || 0)
  })
  result.total = r2(result.total)
  return result
}
