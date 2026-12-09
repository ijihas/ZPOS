// The line grid of purchase documents (Figma purchase invoice): product, unit, quantity, free quantity (invoices),
// rate, discount, tax %, tax and line total, with an entry bar that adds products by search or barcode scan (a scan of
// a product already on the bill adds one to that line). Amounts shown here are an estimate with the same rules as the
// server; the server recalculates everything when the document is saved.
import { MoreHorizontal, Plus, ScanBarcode, Trash2 } from 'lucide-react'
import { useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { isApiError } from '@/shared/api/client'
import { IconButton, useToast } from '@/shared/ui'
import { lookupBarcode, type DiscountKind, type ItemPick } from '../api'
import { estimate, lineFromPick, type LineDraft, type PriceBasis } from './purchaseLineDrafts'
import { useFormat } from './format'
import { ItemPickerModal } from './ItemPickerModal'

type Props = {
  lines: LineDraft[]
  onChange: (lines: LineDraft[]) => void
  readOnly: boolean
  inclusive: boolean
  showFreeQuantity?: boolean
  taxed: boolean
  defaultRate: number
  allowedRates: number[]
  branchId: string | null
  /** Server field errors by line index, e.g. { 0: { quantity: "…" } }. */
  lineErrors?: Record<number, Record<string, string>>
  /** The price new lines start at (sales invoices use the selling price). */
  priceBy?: PriceBasis
  /** Show stock available at the branch under each product (sales). */
  showAvailable?: boolean
}

export function PurchaseLinesGrid({ lines, onChange, readOnly, inclusive, showFreeQuantity, taxed, defaultRate, allowedRates, branchId, lineErrors, priceBy = 'purchase', showAvailable }: Props) {
  const { t } = useTranslation('inventory')
  const toast = useToast()
  const f = useFormat()
  const entry = useRef<HTMLInputElement>(null)
  const [entryText, setEntryText] = useState('')
  const [picker, setPicker] = useState<{ open: boolean; query: string }>({ open: false, query: '' })
  const [scanning, setScanning] = useState(false)

  const update = (key: string, change: Partial<LineDraft>) => onChange(lines.map((l) => (l.key === key ? { ...l, ...change } : l)))

  /** Adds products; a product already on the bill in the same unit gets +1 instead of a second line. */
  const addPicks = (picks: ItemPick[], unit?: string | null) => {
    let next = [...lines]
    for (const pick of picks) {
      const u = unit ?? pick.matchedUnit ?? pick.baseUnit
      const existing = next.find((l) => l.itemId === pick.id && l.unit === u && !l.purchaseOrderLineId)
      if (existing) next = next.map((l) => (l === existing ? { ...l, quantity: String(Number(l.quantity || 0) + 1) } : l))
      else next.push(lineFromPick(pick, defaultRate, taxed, u, priceBy))
    }
    onChange(next)
  }

  /** Enter in the entry bar: an exact barcode/code adds the product, anything else opens the search. */
  const submitEntry = async () => {
    const text = entryText.trim()
    if (!text) return setPicker({ open: true, query: '' })
    setScanning(true)
    try {
      const found = await lookupBarcode(text, branchId)
      addPicks([found], found.matchedUnit)
      setEntryText('')
      toast.success(t('lines.added', { name: found.name }))
    } catch (error) {
      if (isApiError(error) && error.status === 404) setPicker({ open: true, query: text })
      else toast.error(t('lines.scanFailed'))
    } finally {
      setScanning(false)
      entry.current?.focus()
    }
  }

  const unitOptions = (l: LineDraft) => [l.baseUnit, ...l.units.map((u) => u.unit).filter((u) => u !== l.baseUnit)]
  const cell = 'h-8 w-full rounded-md border border-transparent bg-transparent px-2 text-[13px] tabular-nums hover:border-line focus:border-brand-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-brand-100 disabled:hover:border-transparent'
  const errorCell = 'border-red-400 bg-red-50/40'

  return (
    <div>
      <div className="relative overflow-x-auto">
        <table className="w-full min-w-[920px] text-[13px]">
          <thead className="border-b border-line bg-gray-50/60 text-[11px] text-muted">
            <tr>
              <th scope="col" className="w-8 px-2 py-2 text-start font-medium">#</th>
              <th scope="col" className="px-2 py-2 text-start font-medium">{t('lines.product')}</th>
              <th scope="col" className="w-20 px-2 py-2 text-start font-medium">{t('lines.unit')}</th>
              <th scope="col" className="w-20 px-2 py-2 text-end font-medium">{t('lines.quantity')}</th>
              {showFreeQuantity && <th scope="col" className="w-20 px-2 py-2 text-end font-medium">{t('lines.freeQuantity')}</th>}
              <th scope="col" className="w-24 px-2 py-2 text-end font-medium">{t('lines.rate')}</th>
              <th scope="col" className="w-32 px-2 py-2 text-end font-medium">{t('lines.discount')}</th>
              {taxed && <th scope="col" className="w-20 px-2 py-2 text-end font-medium">{t('lines.taxRate')}</th>}
              {taxed && <th scope="col" className="w-24 px-2 py-2 text-end font-medium">{t('lines.tax')}</th>}
              <th scope="col" className="w-28 px-2 py-2 text-end font-medium">{t('lines.total')}</th>
              {!readOnly && <th scope="col" className="w-10 px-2 py-2"><span className="sr-only">{t('actions')}</span></th>}
            </tr>
          </thead>
          <tbody className="divide-y divide-line">
            {lines.map((l, index) => {
              const e = estimate(l, inclusive)
              const err = lineErrors?.[index] ?? {}
              return (
                <tr key={l.key} className="align-top">
                  <td className="px-2 py-2 text-muted">{index + 1}</td>
                  <td className="px-2 py-1.5">
                    <p className="font-medium text-ink">{l.name}</p>
                    <p className="text-[11px] text-muted" dir="ltr">
                      {l.code}
                      {l.purchaseOrderLineId && ` · ${t('lines.fromOrder')}`}
                    </p>
                    {showAvailable && !readOnly && (
                      <p className={`text-[11px] ${l.available < Number(l.quantity || 0) * (l.unit === l.baseUnit ? 1 : (l.units.find((u) => u.unit === l.unit)?.factor ?? 1)) ? 'text-amber-700' : 'text-muted'}`}>
                        {t('lines.available', { quantity: f.qty(l.available), unit: l.baseUnit })}
                      </p>
                    )}
                    {err.itemId && <p className="text-[11px] text-red-600">{err.itemId}</p>}
                  </td>
                  <td className="px-1 py-1.5">
                    <select
                      aria-label={t('lines.unitOf', { name: l.name })}
                      value={l.unit}
                      disabled={readOnly || !!l.purchaseOrderLineId}
                      onChange={(ev) => update(l.key, { unit: ev.target.value })}
                      className={cell}
                    >
                      {unitOptions(l).map((u) => (
                        <option key={u} value={u}>
                          {u}
                        </option>
                      ))}
                    </select>
                  </td>
                  <td className="px-1 py-1.5">
                    <input
                      aria-label={t('lines.quantityOf', { name: l.name })}
                      aria-invalid={!!err.quantity || Number(l.quantity) <= 0}
                      type="number"
                      inputMode="decimal"
                      min="0"
                      step="any"
                      dir="ltr"
                      value={l.quantity}
                      disabled={readOnly}
                      onChange={(ev) => update(l.key, { quantity: ev.target.value })}
                      className={`${cell} text-end ${err.quantity || Number(l.quantity) <= 0 ? errorCell : ''}`}
                    />
                    {err.quantity && <p className="px-2 text-[11px] text-red-600">{err.quantity}</p>}
                  </td>
                  {showFreeQuantity && (
                    <td className="px-1 py-1.5">
                      <input
                        aria-label={t('lines.freeQuantityOf', { name: l.name })}
                        type="number"
                        inputMode="decimal"
                        min="0"
                        step="any"
                        dir="ltr"
                        value={l.freeQuantity}
                        disabled={readOnly}
                        onChange={(ev) => update(l.key, { freeQuantity: ev.target.value })}
                        className={`${cell} text-end`}
                      />
                    </td>
                  )}
                  <td className="px-1 py-1.5">
                    <input
                      aria-label={t('lines.rateOf', { name: l.name })}
                      type="number"
                      inputMode="decimal"
                      min="0"
                      step="any"
                      dir="ltr"
                      value={l.rate}
                      disabled={readOnly}
                      onChange={(ev) => update(l.key, { rate: ev.target.value })}
                      className={`${cell} text-end ${err.rate ? errorCell : ''}`}
                    />
                  </td>
                  <td className="px-1 py-1.5">
                    <div className="flex">
                      <input
                        aria-label={t('lines.discountOf', { name: l.name })}
                        type="number"
                        inputMode="decimal"
                        min="0"
                        step="any"
                        dir="ltr"
                        value={l.discountValue}
                        disabled={readOnly}
                        onChange={(ev) => update(l.key, { discountValue: ev.target.value })}
                        className={`${cell} text-end ${err.discount ? errorCell : ''}`}
                      />
                      <select
                        aria-label={t('lines.discountKind')}
                        value={l.discountKind}
                        disabled={readOnly}
                        onChange={(ev) => update(l.key, { discountKind: ev.target.value as DiscountKind })}
                        className="h-8 rounded-md bg-transparent px-1 text-xs text-muted focus:outline-none"
                      >
                        <option value="Percent">%</option>
                        <option value="Amount">{f.currency}</option>
                      </select>
                    </div>
                  </td>
                  {taxed && (
                    <td className="px-1 py-1.5">
                      <select
                        aria-label={t('lines.taxRateOf', { name: l.name })}
                        value={l.taxRate}
                        disabled={readOnly}
                        onChange={(ev) => update(l.key, { taxRate: ev.target.value })}
                        className={`${cell} text-end`}
                      >
                        {[...new Set([...allowedRates, Number(l.taxRate)])].map((r) => (
                          <option key={r} value={r}>
                            {r}%
                          </option>
                        ))}
                      </select>
                    </td>
                  )}
                  {taxed && <td className="px-2 py-2.5 text-end text-muted tabular-nums" dir="ltr">{f.cost(e.tax)}</td>}
                  <td className="px-2 py-2.5 text-end font-medium tabular-nums" dir="ltr">{f.money(e.total)}</td>
                  {!readOnly && (
                    <td className="px-1 py-1.5">
                      <IconButton label={t('lines.remove', { name: l.name })} onClick={() => onChange(lines.filter((x) => x.key !== l.key))} className="hover:text-red-600">
                        <Trash2 size={15} strokeWidth={1.75} />
                      </IconButton>
                    </td>
                  )}
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>

      {!readOnly && (
        <div className="flex flex-col gap-2 border-t border-line p-3 sm:flex-row">
          <div className="relative flex-1">
            <ScanBarcode size={16} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute start-3 top-1/2 -translate-y-1/2 text-muted" />
            <input
              ref={entry}
              value={entryText}
              onChange={(e) => setEntryText(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === 'Enter') {
                  e.preventDefault()
                  void submitEntry()
                }
              }}
              disabled={scanning}
              placeholder={t('lines.entryPlaceholder')}
              aria-label={t('lines.entry')}
              className="focus-ring h-10 w-full rounded-lg border border-dashed border-gray-300 bg-gray-50/60 ps-9 pe-3 text-[13px]"
            />
          </div>
          <button
            type="button"
            onClick={() => setPicker({ open: true, query: entryText.trim() })}
            className="focus-ring inline-flex h-10 items-center justify-center gap-2 rounded-lg border border-line px-3 text-[13px] font-medium text-ink hover:bg-gray-50"
          >
            <Plus size={15} strokeWidth={2} aria-hidden="true" />
            {t('lines.addProducts')}
          </button>
        </div>
      )}
      {lines.length > 0 && (
        <p className="flex items-center gap-1.5 border-t border-line px-3 py-2 text-[11px] text-muted">
          <MoreHorizontal size={13} aria-hidden="true" />
          {t(showFreeQuantity ? 'lines.summary' : 'lines.summaryNoFree', {
            items: lines.length,
            quantity: f.qty(lines.reduce((s, l) => s + Number(l.quantity || 0), 0)),
            free: f.qty(lines.reduce((s, l) => s + Number(l.freeQuantity || 0), 0)),
          })}
        </p>
      )}

      <ItemPickerModal
        open={picker.open}
        initialQuery={picker.query}
        branchId={branchId}
        onClose={() => {
          setPicker({ open: false, query: '' })
          setEntryText('')
          entry.current?.focus()
        }}
        onAdd={(picks) => addPicks(picks)}
      />
    </div>
  )
}
