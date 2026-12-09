// Choose the buyer of a sales invoice: search saved customers (name, phone) or sell to a walk-in buyer.
import { Search, UserRound } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useCustomers, type CustomerListItem } from '@/core/customers/api'
import { Button, Modal, Skeleton } from '@/shared/ui'
import { useFormat } from './format'

export function CustomerPickerModal({ open, onClose, onPick, onWalkIn }: {
  open: boolean
  onClose: () => void
  onPick: (c: CustomerListItem) => void
  onWalkIn: () => void
}) {
  const { t } = useTranslation('inventory')
  const f = useFormat()
  const [query, setQuery] = useState('')
  const [debounced, setDebounced] = useState('')

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(query.trim()), 200)
    return () => clearTimeout(timer)
  }, [query])

  const customers = useCustomers(debounced, '', 1)
  const list = customers.data?.items ?? []

  return (
    <Modal open={open} title={t('sales.chooseCustomer')} onClose={onClose}>
      <div className="space-y-3 text-ink">
        <div className="relative">
          <Search size={16} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute start-3 top-1/2 -translate-y-1/2 text-muted" />
          <input
            type="search"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder={t('sales.customerSearch')}
            aria-label={t('sales.customerSearch')}
            className="focus-ring h-10 w-full rounded-lg border border-line ps-9 pe-3 text-[13px]"
            autoFocus
          />
        </div>
        <ul className="max-h-[45vh] space-y-2 overflow-y-auto">
          {customers.isPending && [0, 1].map((i) => <Skeleton key={i} className="h-14 rounded-lg" />)}
          {customers.isSuccess && list.length === 0 && <li className="rounded-lg bg-gray-50 px-4 py-6 text-center text-xs text-muted">{t('sales.noCustomers')}</li>}
          {list.map((c) => (
            <li key={c.id}>
              <button type="button" onClick={() => (onPick(c), onClose())} className="focus-ring flex w-full items-center justify-between gap-3 rounded-lg bg-gray-50 px-4 py-3 text-start hover:bg-brand-50/60">
                <span className="min-w-0">
                  <span className="block truncate text-[13px] font-semibold">{c.name}</span>
                  <span className="mt-0.5 block text-xs text-muted" dir="ltr">{c.phone}</span>
                </span>
                {c.balance !== 0 && (
                  <span className="shrink-0 text-end text-xs text-muted">
                    {t('sales.owes')}
                    <span className="block font-medium tabular-nums text-ink" dir="ltr">{f.money(c.balance)}</span>
                  </span>
                )}
              </button>
            </li>
          ))}
        </ul>
        <div className="flex justify-between border-t border-line pt-3">
          <Button variant="ghost" onClick={() => (onWalkIn(), onClose())}>
            <UserRound size={15} strokeWidth={1.75} aria-hidden="true" />
            {t('sales.walkIn')}
          </Button>
          <Button variant="outline" onClick={onClose}>
            {t('actions.cancel', { ns: 'common' })}
          </Button>
        </div>
      </div>
    </Modal>
  )
}
