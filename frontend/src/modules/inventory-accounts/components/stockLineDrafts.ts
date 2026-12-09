// Stock document lines while editing (transfers, adjustments).
import type { ItemPick, ItemUnit } from '../api'

export type StockLineDraft = {
  key: string
  itemId: string
  code: string
  name: string
  baseUnit: string
  units: ItemUnit[]
  available: number
  averageCost: number
  unit: string
  quantity: string
  unitCost: string
}

let seed = 0
export const stockLineFromPick = (p: ItemPick, quantity = '1'): StockLineDraft => ({
  key: `s${++seed}`,
  itemId: p.id,
  code: p.code,
  name: p.name,
  baseUnit: p.baseUnit,
  units: p.units,
  available: p.available,
  averageCost: p.averageCost,
  unit: p.matchedUnit ?? p.baseUnit,
  quantity,
  unitCost: '',
})

export const stockLineFromSaved = (l: { itemId: string; itemCode: string; itemName: string; unit: string; factor: number; quantity: number; unitCost: number | null; available: number }): StockLineDraft => ({
  key: `s${++seed}`,
  itemId: l.itemId,
  code: l.itemCode,
  name: l.itemName,
  baseUnit: l.factor === 1 ? l.unit : l.unit,
  units: l.factor !== 1 ? [{ unit: l.unit, factor: l.factor, sellingPrice: null }] : [],
  available: l.available,
  averageCost: 0,
  unit: l.unit,
  quantity: String(l.quantity),
  unitCost: l.unitCost == null ? '' : String(l.unitCost),
})

