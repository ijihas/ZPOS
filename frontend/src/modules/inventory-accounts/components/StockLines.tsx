// Lines of stock documents (transfers, adjustments): stock items only, with what is available at the branch. Transfers
// take a positive quantity in a unit; adjustments a signed change in base units (− for loss, + for found) and, for an
// increase, an optional cost (empty = the current average).
import { Plus, ScanBarcode, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { isApiError } from '@/shared/api/client'
import { IconButton, useToast } from '@/shared/ui'
import { lookupBarcode, type ItemPick } from '../api'
import { stockLineFromPick, type StockLineDraft } from './stockLineDrafts'
import { useFormat } from './format'
import { ItemPickerModal } from './ItemPickerModal'

type Props = {
  lines: StockLineDraft[]
  onChange: (lines: StockLineDraft[]) => void
  readOnly: boolean
  branchId: string | null
  mode: 'transfer' | 'adjustment'
}

export function StockLinesGrid({ lines, onChange, readOnly, branchId, mode }: Props) {
  const { t } = useTranslation('inventory')
  const toast = useToast()
  const f = useFormat()
  const [picker, setPicker] = useState<{ open: boolean; query: string }>({ open: false, query: '' })
  const [entry, setEntry] = useState('')
  const update = (key: string, change: Partial<StockLineDraft>) => onChange(lines.map((l) => (l.key === key ? { ...l, ...change } : l)))
  const add = (picks: ItemPick[]) => {
    const fresh = picks.filter((p) => p.type === 'Stock' && !lines.some((l) => l.itemId === p.id))
    onChange([...lines, ...fresh.map((p) => stockLineFromPick(p, mode === 'adjustment' ? '-1' : '1'))])
  }

  const scan = async () => {
    const text = entry.trim()
    if (!text) return setPicker({ open: true, query: '' })
    try {
      add([await lookupBarcode(text, branchId)])
      setEntry('')
    } catch (e) {
      if (isApiError(e) && e.status === 404) setPicker({ open: true, query: text })
      else toast.error(t('lines.scanFailed'))
    }
  }

  const cell = 'h-8 w-full rounded-md border border-line bg-white px-2 text-[13px] tabular-nums focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-100 disabled:border-transparent disabled:bg-transparent'

  return (
    <div>
      <div className="relative overflow-x-auto">
        <table className="w-full min-w-[640px] text-[13px]">
          <thead className="border-b border-line bg-gray-50/60 text-[11px] text-muted">
            <tr>
              <th scope="col" className="w-8 px-3 py-2 text-start font-medium">#</th>
              <th scope="col" className="px-3 py-2 text-start font-medium">{t('lines.product')}</th>
              <th scope="col" className="w-28 px-3 py-2 text-end font-medium">{t('stockDocs.available')}</th>
              {mode === 'transfer' && <th scope="col" className="w-24 px-3 py-2 text-start font-medium">{t('lines.unit')}</th>}
              <th scope="col" className="w-32 px-3 py-2 text-end font-medium">{mode === 'transfer' ? t('lines.quantity') : t('stockDocs.change')}</th>
              {mode === 'adjustment' && <th scope="col" className="w-32 px-3 py-2 text-end font-medium">{t('stockDocs.unitCost')}</th>}
              {!readOnly && <th scope="col" className="w-10"><span className="sr-only">{t('actions')}</span></th>}
            </tr>
          </thead>
          <tbody className="divide-y divide-line">
            {lines.length === 0 && (
              <tr><td colSpan={6} className="px-3 py-6 text-center text-xs text-muted">{t('stockDocs.noLines')}</td></tr>
            )}
            {lines.map((l, i) => {
              const qty = Number(l.quantity || 0)
              const factor = l.unit === l.baseUnit ? 1 : (l.units.find((u) => u.unit === l.unit)?.factor ?? 1)
              const after = mode === 'transfer' ? l.available - qty * factor : l.available + qty
              return (
                <tr key={l.key}>
                  <td className="px-3 py-2 text-muted">{i + 1}</td>
                  <td className="px-3 py-2">
                    <p className="font-medium text-ink">{l.name}</p>
                    <p className="text-[11px] text-muted" dir="ltr">{l.code}</p>
                  </td>
                  <td className="px-3 py-2 text-end tabular-nums" dir="ltr">
                    <span className="text-muted">{f.qty(l.available)} {l.baseUnit}</span>
                    {!readOnly && (
                      <span className={`block text-[11px] ${after < 0 ? 'text-red-600' : 'text-muted'}`}>
                        → {f.qty(after)}{after < 0 && ` · ${t('stockDocs.goesNegative')}`}
                      </span>
                    )}
                  </td>
                  {mode === 'transfer' && (
                    <td className="px-2 py-1.5">
                      <select aria-label={t('lines.unitOf', { name: l.name })} value={l.unit} disabled={readOnly} onChange={(e) => update(l.key, { unit: e.target.value })} className={cell}>
                        {[l.baseUnit, ...l.units.map((u) => u.unit).filter((u) => u !== l.baseUnit)].map((u) => <option key={u} value={u}>{u}</option>)}
                      </select>
                    </td>
                  )}
                  <td className="px-2 py-1.5">
                    <input
                      aria-label={t('lines.quantityOf', { name: l.name })}
                      type="number"
                      inputMode="decimal"
                      step="any"
                      min={mode === 'transfer' ? '0' : undefined}
                      dir="ltr"
                      value={l.quantity}
                      disabled={readOnly}
                      onChange={(e) => update(l.key, { quantity: e.target.value })}
                      className={`${cell} text-end ${qty === 0 || (mode === 'transfer' && qty < 0) ? 'border-red-400' : ''}`}
                    />
                  </td>
                  {mode === 'adjustment' && (
                    <td className="px-2 py-1.5">
                      <input
                        aria-label={t('stockDocs.unitCostOf', { name: l.name })}
                        type="number"
                        inputMode="decimal"
                        min="0"
                        step="any"
                        dir="ltr"
                        value={l.unitCost}
                        placeholder={qty > 0 ? t('stockDocs.averageCost') : '—'}
                        disabled={readOnly || qty <= 0}
                        onChange={(e) => update(l.key, { unitCost: e.target.value })}
                        className={`${cell} text-end`}
                      />
                    </td>
                  )}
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
              value={entry}
              onChange={(e) => setEntry(e.target.value)}
              onKeyDown={(e) => e.key === 'Enter' && (e.preventDefault(), void scan())}
              placeholder={t('lines.entryPlaceholder')}
              aria-label={t('lines.entry')}
              className="focus-ring h-10 w-full rounded-lg border border-dashed border-gray-300 bg-gray-50/60 ps-9 pe-3 text-[13px]"
            />
          </div>
          <button type="button" onClick={() => setPicker({ open: true, query: entry.trim() })}
            className="focus-ring inline-flex h-10 items-center justify-center gap-2 rounded-lg border border-line px-3 text-[13px] font-medium text-ink hover:bg-gray-50">
            <Plus size={15} strokeWidth={2} aria-hidden="true" />
            {t('lines.addProducts')}
          </button>
        </div>
      )}
      <ItemPickerModal open={picker.open} initialQuery={picker.query} branchId={branchId} stockOnly price="cost"
        onClose={() => (setPicker({ open: false, query: '' }), setEntry(''))} onAdd={add} />
    </div>
  )
}
