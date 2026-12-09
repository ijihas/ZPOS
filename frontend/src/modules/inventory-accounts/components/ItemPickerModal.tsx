// Figma "Add Products": search by name, code or barcode; each result shows code · unit · available · price; tick
// several and add them together. A selected product gets a blue border and a check.
import { Check, PackageSearch, Search } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Modal, Skeleton } from '@/shared/ui'
import { useItemSearch, type ItemPick } from '../api'
import { useFormat } from './format'

type Props = {
  open: boolean
  onClose: () => void
  onAdd: (items: ItemPick[]) => void
  branchId: string | null
  initialQuery?: string
  /** Only stock items (transfers, adjustments). */
  stockOnly?: boolean
  /** Which price to show: purchase (documents with suppliers) or average cost (stock documents). */
  price?: 'purchase' | 'cost'
}

export function ItemPickerModal(props: Props) {
  const { t } = useTranslation('inventory')
  const [opening, setOpening] = useState(0)
  const [wasOpen, setWasOpen] = useState(props.open)
  // A new opening starts with a fresh search and selection (the body remounts).
  if (props.open !== wasOpen) {
    setWasOpen(props.open)
    if (props.open) setOpening((n) => n + 1)
  }
  return (
    <Modal open={props.open} size="lg" title={t('picker.title')} onClose={props.onClose}>
      <PickerBody key={opening} {...props} />
    </Modal>
  )
}

function PickerBody({ open, onClose, onAdd, branchId, initialQuery = '', stockOnly = false, price = 'purchase' }: Props) {
  const { t } = useTranslation('inventory')
  const f = useFormat()
  const [query, setQuery] = useState(initialQuery)
  const [debounced, setDebounced] = useState(initialQuery)
  const [selected, setSelected] = useState<Map<string, ItemPick>>(new Map())

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(query.trim()), 200)
    return () => clearTimeout(timer)
  }, [query])

  const results = useItemSearch(debounced, branchId, stockOnly, open)

  const toggle = (item: ItemPick) =>
    setSelected((current) => {
      const next = new Map(current)
      if (next.has(item.id)) next.delete(item.id)
      else next.set(item.id, item)
      return next
    })

  const add = () => {
    onAdd([...selected.values()])
    onClose()
  }

  return (
    <div className="space-y-3 text-ink">
        <label htmlFor="item-picker-search" className="text-xs text-muted">
          {t('picker.searchLabel')}
        </label>
        <div className="relative">
          <Search size={16} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute start-3 top-1/2 -translate-y-1/2 text-muted" />
          <input
            id="item-picker-search"
            type="search"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === 'Enter' && results.data?.length === 1) {
                e.preventDefault()
                toggle(results.data[0])
              }
            }}
            className="focus-ring h-10 w-full rounded-lg border border-line ps-9 pe-3 text-[13px]"
            autoFocus
          />
        </div>

        <ul role="listbox" aria-multiselectable="true" aria-label={t('picker.results')} className="max-h-[50vh] space-y-2 overflow-y-auto pe-1">
          {results.isPending && [0, 1, 2].map((i) => <Skeleton key={i} className="h-16 rounded-lg" />)}
          {results.data?.length === 0 && (
            <li className="flex flex-col items-center rounded-lg bg-gray-50 px-4 py-8 text-center text-xs text-muted">
              <PackageSearch size={20} strokeWidth={1.75} aria-hidden="true" className="mb-2" />
              {t('picker.noResults')}
            </li>
          )}
          {results.data?.map((item) => {
            const isSelected = selected.has(item.id)
            const shown = price === 'cost' ? item.averageCost : item.purchasePrice
            return (
              <li key={item.id} role="option" aria-selected={isSelected}>
                <button
                  type="button"
                  onClick={() => toggle(item)}
                  className={`focus-ring flex w-full items-center justify-between gap-3 rounded-lg border px-4 py-3 text-start transition-colors ${
                    isSelected ? 'border-brand-500 bg-brand-50/60 ring-1 ring-brand-500' : 'border-transparent bg-gray-50 hover:border-line hover:bg-white'
                  }`}
                >
                  <span className="min-w-0">
                    <span className="block truncate text-[13px] font-semibold">{item.name}</span>
                    <span className="mt-0.5 block text-xs text-muted" dir="ltr">
                      {item.code} · {item.baseUnit} · {t('picker.available', { qty: f.qty(item.available) })} · {f.money(shown)}
                    </span>
                  </span>
                  <span
                    aria-hidden="true"
                    className={`flex size-5 shrink-0 items-center justify-center rounded-full border ${isSelected ? 'border-brand-600 bg-brand-600 text-white' : 'border-gray-300 bg-white'}`}
                  >
                    {isSelected && <Check size={12} strokeWidth={3} />}
                  </span>
                </button>
              </li>
            )
          })}
        </ul>

        <div className="flex items-center justify-between gap-3 border-t border-line pt-3">
          <span className="text-xs text-muted" aria-live="polite">
            {t('picker.selected', { count: selected.size })}
          </span>
          <Button onClick={add} disabled={selected.size === 0}>
            {t('picker.add')}
          </Button>
        </div>
    </div>
  )
}
