// Purchases: purchase invoices (searchable, by status, paged), purchase orders and purchase returns, each with its
// "New" action. The tab is kept in the URL (?tab=orders).
import { ChevronLeft, ChevronRight, Plus, Search, ShoppingBag } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { errorMessage } from '@/shared/forms'
import { Button, EmptyState, FormError, IconButton, PageHeader } from '@/shared/ui'
import { usePurchaseInvoices, usePurchaseOrders, usePurchaseReturns, type DocumentStatus } from '../api'
import { StatusPill } from '../components/common'
import { tdClass, thClass, useFormat } from '../components/format'
import { SimpleTable, SkeletonRows } from '../components/SimpleTable'

type Tab = 'invoices' | 'orders' | 'returns'

export default function PurchasesPage() {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const tab = (params.get('tab') as Tab) || 'invoices'
  const newPath = { invoices: '/inventory/purchases/invoices/new', orders: '/inventory/purchases/orders/new', returns: '/inventory/purchases/returns/new' }[tab]

  return (
    <section>
      <PageHeader
        title={t('purchases.title')}
        description={t('purchases.description')}
        actions={
          <Button onClick={() => navigate(newPath)}>
            <Plus size={16} strokeWidth={2} aria-hidden="true" />
            {t(`purchases.new.${tab}`)}
          </Button>
        }
      />
      <div role="tablist" aria-label={t('purchases.title')} className="mb-4 flex gap-1 overflow-x-auto rounded-xl bg-gray-100/80 p-1">
        {(['invoices', 'orders', 'returns'] as const).map((k) => (
          <button
            key={k}
            type="button"
            role="tab"
            aria-selected={tab === k}
            onClick={() => setParams(k === 'invoices' ? {} : { tab: k }, { replace: true })}
            className={`focus-ring h-8 shrink-0 rounded-lg px-3 text-[13px] font-medium ${tab === k ? 'bg-white text-ink shadow-sm ring-1 ring-line' : 'text-muted hover:text-ink'}`}
          >
            {t(`purchases.tabs.${k}`)}
          </button>
        ))}
      </div>
      {tab === 'invoices' && <InvoiceList />}
      {tab === 'orders' && <OrderList />}
      {tab === 'returns' && <ReturnList />}
    </section>
  )
}

function InvoiceList() {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const f = useFormat()
  const [draft, setDraft] = useState('')
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState<DocumentStatus | ''>('')
  const [page, setPage] = useState(1)
  const invoices = usePurchaseInvoices({ search, status, page })

  useEffect(() => {
    const timer = setTimeout(() => (setSearch(draft.trim()), setPage(1)), 250)
    return () => clearTimeout(timer)
  }, [draft])

  const data = invoices.data
  const pages = data ? Math.max(1, Math.ceil(data.total / data.pageSize)) : 1

  return (
    <div className="rounded-xl border border-line bg-white">
      <div className="flex flex-col gap-2 border-b border-line p-3 sm:flex-row">
        <div className="relative flex-1 sm:max-w-xs">
          <Search size={16} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute start-3 top-1/2 -translate-y-1/2 text-muted" />
          <input
            type="search"
            value={draft}
            onChange={(e) => setDraft(e.target.value)}
            placeholder={t('purchases.searchPlaceholder')}
            aria-label={t('purchases.search')}
            className="focus-ring h-9 w-full rounded-lg border border-line ps-9 pe-3 text-[13px]"
          />
        </div>
        <select
          value={status}
          onChange={(e) => (setStatus(e.target.value as DocumentStatus | ''), setPage(1))}
          aria-label={t('purchases.statusFilter')}
          className="focus-ring h-9 rounded-lg border border-line px-3 text-[13px]"
        >
          <option value="">{t('purchases.allStatuses')}</option>
          <option value="Draft">{t('status.Draft')}</option>
          <option value="Posted">{t('status.Posted')}</option>
        </select>
      </div>
      {invoices.isError && <div className="p-3"><FormError message={errorMessage(t, invoices.error)} /></div>}
      {data?.total === 0 && !search && !status ? (
        <div className="p-6">
          <EmptyState icon={ShoppingBag} title={t('purchases.empty')} body={t('purchases.emptyBody')}
            action={<Button onClick={() => navigate('/inventory/purchases/invoices/new')}>{t('purchases.new.invoices')}</Button>} />
        </div>
      ) : (
        <div className="relative overflow-x-auto">
          <table className="w-full min-w-[720px] text-[13px]">
            <thead className="border-b border-line bg-gray-50/60">
              <tr>
                <th scope="col" className={thClass}>{t('purchases.number')}</th>
                <th scope="col" className={thClass}>{t('purchases.date')}</th>
                <th scope="col" className={thClass}>{t('purchases.supplier')}</th>
                <th scope="col" className={thClass}>{t('purchases.supplierInvoice')}</th>
                <th scope="col" className={thClass}>{t('purchases.branch')}</th>
                <th scope="col" className={`${thClass} text-end`}>{t('purchases.total')}</th>
                <th scope="col" className={thClass}>{t('purchases.status')}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-line">
              {invoices.isPending && <SkeletonRows cols={7} />}
              {data?.items.map((p) => (
                <tr key={p.id} className="cursor-pointer hover:bg-gray-50/60" onClick={() => navigate(`/inventory/purchases/invoices/${p.id}`)}>
                  <td className={tdClass}>
                    <Link to={`/inventory/purchases/invoices/${p.id}`} onClick={(e) => e.stopPropagation()} className="focus-ring rounded font-medium text-ink" dir="ltr">
                      {p.number}
                    </Link>
                  </td>
                  <td className={`${tdClass} text-muted`}>{f.date(p.date)}</td>
                  <td className={tdClass}>{p.supplierName}</td>
                  <td className={`${tdClass} text-muted`} dir="ltr">{p.supplierInvoiceNumber}</td>
                  <td className={`${tdClass} text-muted`}>{p.branchName}</td>
                  <td className={`${tdClass} text-end font-medium tabular-nums`} dir="ltr">{f.money(p.grandTotal)}</td>
                  <td className={tdClass}><StatusPill status={p.status} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {data && data.total > data.pageSize && (
        <div className="flex items-center justify-between border-t border-line px-3 py-2 text-xs text-muted">
          <span>{t('pageOf', { page, pages })}</span>
          <span className="flex gap-1">
            <IconButton label={t('previous')} disabled={page <= 1} onClick={() => setPage(page - 1)}>
              <ChevronLeft size={16} className="rtl:-scale-x-100" />
            </IconButton>
            <IconButton label={t('next')} disabled={page >= pages} onClick={() => setPage(page + 1)}>
              <ChevronRight size={16} className="rtl:-scale-x-100" />
            </IconButton>
          </span>
        </div>
      )}
    </div>
  )
}

function OrderList() {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const f = useFormat()
  const orders = usePurchaseOrders()
  return (
    <SimpleTable
      loading={orders.isPending}
      empty={orders.data?.length === 0 ? t('purchases.noOrders') : null}
      head={[t('purchases.number'), t('purchases.date'), t('purchases.supplier'), t('purchases.openQuantity'), t('purchases.total'), t('purchases.status')]}
      endColumns={[3, 4]}
      rows={(orders.data ?? []).map((o) => ({
        key: o.id,
        onOpen: () => navigate(`/inventory/purchases/orders/${o.id}`),
        cells: [o.number, f.date(o.date), o.supplierName, f.qty(o.openQuantity), f.money(o.grandTotal), <StatusPill key="s" status={o.status} />],
      }))}
    />
  )
}

function ReturnList() {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const f = useFormat()
  const returns = usePurchaseReturns()
  return (
    <SimpleTable
      loading={returns.isPending}
      empty={returns.data?.length === 0 ? t('purchases.noReturns') : null}
      head={[t('purchases.number'), t('purchases.date'), t('purchases.supplier'), t('purchases.total'), t('purchases.status')]}
      endColumns={[3]}
      rows={(returns.data ?? []).map((r) => ({
        key: r.id,
        onOpen: () => navigate(`/inventory/purchases/returns/${r.id}`),
        cells: [r.number, f.date(r.date), r.supplierName, f.money(r.grandTotal), <StatusPill key="s" status={r.status} />],
      }))}
    />
  )
}
