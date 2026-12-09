// Sales invoices (Phase 4B): searchable by number or customer, filtered by status, paged, with "New sales invoice".
import { ChevronLeft, ChevronRight, Plus, Receipt, Search } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { errorMessage } from '@/shared/forms'
import { Button, EmptyState, FormError, IconButton, PageHeader } from '@/shared/ui'
import { useSalesInvoices, type DocumentStatus } from '../api'
import { StatusPill } from '../components/common'
import { tdClass, thClass, useFormat } from '../components/format'
import { SkeletonRows } from '../components/SimpleTable'

export default function SalesPage() {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const f = useFormat()
  const [draft, setDraft] = useState('')
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState<DocumentStatus | ''>('')
  const [page, setPage] = useState(1)
  const invoices = useSalesInvoices({ search, status, page })

  useEffect(() => {
    const timer = setTimeout(() => (setSearch(draft.trim()), setPage(1)), 250)
    return () => clearTimeout(timer)
  }, [draft])

  const data = invoices.data
  const pages = data ? Math.max(1, Math.ceil(data.total / data.pageSize)) : 1
  const newInvoice = () => navigate('/inventory/sales/new')

  return (
    <section>
      <PageHeader
        title={t('sales.title')}
        description={t('sales.description')}
        actions={
          <Button onClick={newInvoice}>
            <Plus size={16} strokeWidth={2} aria-hidden="true" />
            {t('sales.newInvoice')}
          </Button>
        }
      />
      <div className="rounded-xl border border-line bg-white">
        <div className="flex flex-col gap-2 border-b border-line p-3 sm:flex-row">
          <div className="relative flex-1 sm:max-w-xs">
            <Search size={16} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute start-3 top-1/2 -translate-y-1/2 text-muted" />
            <input
              type="search"
              value={draft}
              onChange={(e) => setDraft(e.target.value)}
              placeholder={t('sales.searchPlaceholder')}
              aria-label={t('sales.search')}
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
            <EmptyState icon={Receipt} title={t('sales.empty')} body={t('sales.emptyBody')} action={<Button onClick={newInvoice}>{t('sales.newInvoice')}</Button>} />
          </div>
        ) : (
          <div className="relative overflow-x-auto">
            <table className="w-full min-w-[720px] text-[13px]">
              <thead className="border-b border-line bg-gray-50/60">
                <tr>
                  <th scope="col" className={thClass}>{t('purchases.number')}</th>
                  <th scope="col" className={thClass}>{t('sales.date')}</th>
                  <th scope="col" className={thClass}>{t('sales.customer')}</th>
                  <th scope="col" className={thClass}>{t('sales.branch')}</th>
                  <th scope="col" className={`${thClass} text-end`}>{t('purchases.total')}</th>
                  <th scope="col" className={`${thClass} text-end`}>{t('sales.balanceDue')}</th>
                  <th scope="col" className={thClass}>{t('purchases.status')}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-line">
                {invoices.isPending && <SkeletonRows cols={7} />}
                {data?.items.map((s) => (
                  <tr key={s.id} className="cursor-pointer hover:bg-gray-50/60" onClick={() => navigate(`/inventory/sales/${s.id}`)}>
                    <td className={tdClass}>
                      <Link to={`/inventory/sales/${s.id}`} onClick={(e) => e.stopPropagation()} className="focus-ring rounded font-medium text-ink" dir="ltr">
                        {s.number}
                      </Link>
                    </td>
                    <td className={`${tdClass} text-muted`}>{f.date(s.date)}</td>
                    <td className={tdClass}>{s.customerName}</td>
                    <td className={`${tdClass} text-muted`}>{s.branchName}</td>
                    <td className={`${tdClass} text-end font-medium tabular-nums`} dir="ltr">{f.money(s.grandTotal)}</td>
                    <td className={`${tdClass} text-end tabular-nums ${s.balanceDue > 0 ? 'text-amber-700' : 'text-muted'}`} dir="ltr">{s.balanceDue > 0 ? f.money(s.balanceDue) : '—'}</td>
                    <td className={tdClass}><StatusPill status={s.status} /></td>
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
    </section>
  )
}
