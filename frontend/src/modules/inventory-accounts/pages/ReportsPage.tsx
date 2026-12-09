// Inventory reports (spec 5.12): stock on hand, stock valuation by category, stock movement (the ledger with running
// balance), low stock / reorder, the purchase register and the sales register (Phase 4B). Filter, download as CSV, or print (save as PDF from the
// browser's print dialog; the shell is hidden when printing).
import { Download, Printer } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router'
import { useCurrentCompany } from '@/core/dashboard/hooks/useDashboard'
import { useBranches } from '@/core/settings/api'
import { errorMessage } from '@/shared/forms'
import { Button, FormError, PageHeader, useToast } from '@/shared/ui'
import {
  downloadFile,
  reportCsvPath,
  useCategories,
  useReport,
  type MovementRow,
  type PurchaseRegisterRow,
  type ReportFilters,
  type ReportKind,
  type SalesRegisterRow,
  type StockOnHandRow,
  type ValuationRow,
} from '../api'
import { StatusPill } from '../components/common'
import { tdClass, thClass, today, useFormat } from '../components/format'
import { SkeletonRows } from '../components/SimpleTable'

const KINDS: ReportKind[] = ['stock-on-hand', 'valuation', 'movement', 'low-stock', 'purchase-register', 'sales-register']
const monthStart = () => today().slice(0, 8) + '01'

type Column<T> = { label: string; value: (r: T) => React.ReactNode; end?: boolean; total?: (rows: T[]) => string }

export default function ReportsPage() {
  const { t } = useTranslation('inventory')
  const toast = useToast()
  const f = useFormat()
  const company = useCurrentCompany()
  const branches = useBranches()
  const categories = useCategories()
  const [params, setParams] = useSearchParams()
  const kind = (KINDS.includes(params.get('report') as ReportKind) ? params.get('report') : 'stock-on-hand') as ReportKind
  const [filters, setFilters] = useState<ReportFilters>({ from: monthStart(), to: today() })
  const dated = kind === 'movement' || kind === 'purchase-register' || kind === 'sales-register'
  const active: ReportFilters = {
    branchId: filters.branchId || undefined,
    categoryId: kind === 'stock-on-hand' || kind === 'valuation' || kind === 'low-stock' ? filters.categoryId || undefined : undefined,
    from: dated ? filters.from : undefined,
    to: dated ? filters.to : undefined,
  }
  const report = useReport<unknown>(kind, active)
  const rows = (report.data ?? []) as never[]

  const columns: Record<ReportKind, Column<never>[]> = {
    'stock-on-hand': [
      { label: t('reports.item'), value: (r: StockOnHandRow) => <ItemCell code={r.code} name={r.name} /> },
      { label: t('reports.category'), value: (r: StockOnHandRow) => r.category ?? '—' },
      { label: t('stock.branch'), value: (r: StockOnHandRow) => r.branchName },
      { label: t('stock.quantity'), value: (r: StockOnHandRow) => `${f.qty(r.quantity)} ${r.unit}`, end: true },
      { label: t('stock.averageCost'), value: (r: StockOnHandRow) => f.cost(r.averageCost), end: true },
      { label: t('stock.value'), value: (r: StockOnHandRow) => f.money(r.value), end: true, total: (rs: StockOnHandRow[]) => f.money(rs.reduce((s, r) => s + r.value, 0)) },
    ] as Column<never>[],
    valuation: [
      { label: t('reports.category'), value: (r: ValuationRow) => (r.category === '—' ? t('reports.uncategorised') : r.category) },
      { label: t('reports.items'), value: (r: ValuationRow) => f.qty(r.items), end: true },
      { label: t('stock.quantity'), value: (r: ValuationRow) => f.qty(r.quantity), end: true },
      { label: t('stock.value'), value: (r: ValuationRow) => f.money(r.value), end: true, total: (rs: ValuationRow[]) => f.money(rs.reduce((s, r) => s + r.value, 0)) },
    ] as Column<never>[],
    movement: [
      { label: t('purchases.date'), value: (r: MovementRow) => f.date(r.date) },
      { label: t('reports.item'), value: (r: MovementRow) => <ItemCell code={r.itemCode} name={r.itemName} /> },
      { label: t('stock.branch'), value: (r: MovementRow) => r.branchName },
      { label: t('reports.type'), value: (r: MovementRow) => t(`movementTypes.${r.type}`, { defaultValue: r.type }) },
      { label: t('reports.reference'), value: (r: MovementRow) => <span dir="ltr">{r.reference ?? '—'}</span> },
      { label: t('stock.quantity'), value: (r: MovementRow) => <span className={r.quantity < 0 ? 'text-red-600' : 'text-emerald-700'}>{r.quantity > 0 ? '+' : ''}{f.qty(r.quantity)}</span>, end: true },
      { label: t('stockDocs.unitCost'), value: (r: MovementRow) => f.cost(r.unitCost), end: true },
      { label: t('reports.balance'), value: (r: MovementRow) => <span className={r.wentNegative ? 'font-medium text-red-600' : ''}>{f.qty(r.balanceQuantity)}</span>, end: true },
    ] as Column<never>[],
    'low-stock': [
      { label: t('reports.item'), value: (r: StockOnHandRow) => <ItemCell code={r.code} name={r.name} /> },
      { label: t('stock.branch'), value: (r: StockOnHandRow) => r.branchName },
      { label: t('stock.quantity'), value: (r: StockOnHandRow) => `${f.qty(r.quantity)} ${r.unit}`, end: true },
      { label: t('reports.reorderLevel'), value: (r: StockOnHandRow) => f.qty(r.reorderLevel), end: true },
      { label: t('items.status'), value: (r: StockOnHandRow) => <StatusPill status={r.state} /> },
    ] as Column<never>[],
    'purchase-register': [
      { label: t('purchases.date'), value: (r: PurchaseRegisterRow) => f.date(r.date) },
      { label: t('purchases.number'), value: (r: PurchaseRegisterRow) => <span dir="ltr">{r.number}</span> },
      { label: t('purchases.supplier'), value: (r: PurchaseRegisterRow) => r.supplierName },
      { label: t('reports.supplierTaxNo'), value: (r: PurchaseRegisterRow) => <span dir="ltr">{r.supplierTaxNumber ?? '—'}</span> },
      { label: t('purchases.supplierInvoice'), value: (r: PurchaseRegisterRow) => <span dir="ltr">{r.supplierInvoiceNumber}</span> },
      { label: t('totals.taxable'), value: (r: PurchaseRegisterRow) => f.money(r.taxableTotal), end: true, total: (rs: PurchaseRegisterRow[]) => f.money(rs.reduce((s, r) => s + r.taxableTotal, 0)) },
      { label: t('reports.tax'), value: (r: PurchaseRegisterRow) => f.money(r.taxTotal), end: true, total: (rs: PurchaseRegisterRow[]) => f.money(rs.reduce((s, r) => s + r.taxTotal, 0)) },
      { label: t('purchases.total'), value: (r: PurchaseRegisterRow) => f.money(r.grandTotal), end: true, total: (rs: PurchaseRegisterRow[]) => f.money(rs.reduce((s, r) => s + r.grandTotal, 0)) },
    ] as Column<never>[],
    'sales-register': [
      { label: t('purchases.date'), value: (r: SalesRegisterRow) => f.date(r.date) },
      { label: t('purchases.number'), value: (r: SalesRegisterRow) => <span dir="ltr">{r.number}</span> },
      { label: t('sales.customer'), value: (r: SalesRegisterRow) => r.customerName },
      { label: t('reports.customerTaxNo'), value: (r: SalesRegisterRow) => <span dir="ltr">{r.customerTaxNumber ?? '—'}</span> },
      { label: t('stock.branch'), value: (r: SalesRegisterRow) => r.branchName },
      { label: t('totals.taxable'), value: (r: SalesRegisterRow) => f.money(r.taxableTotal), end: true, total: (rs: SalesRegisterRow[]) => f.money(rs.reduce((s, r) => s + r.taxableTotal, 0)) },
      { label: t('reports.tax'), value: (r: SalesRegisterRow) => f.money(r.taxTotal), end: true, total: (rs: SalesRegisterRow[]) => f.money(rs.reduce((s, r) => s + r.taxTotal, 0)) },
      { label: t('purchases.total'), value: (r: SalesRegisterRow) => f.money(r.grandTotal), end: true, total: (rs: SalesRegisterRow[]) => f.money(rs.reduce((s, r) => s + r.grandTotal, 0)) },
      { label: t('sales.balanceDue'), value: (r: SalesRegisterRow) => f.money(r.balanceDue), end: true, total: (rs: SalesRegisterRow[]) => f.money(rs.reduce((s, r) => s + r.balanceDue, 0)) },
    ] as Column<never>[],
  }
  const cols = columns[kind]
  const hasTotals = cols.some((c) => c.total)

  return (
    <section>
      <PageHeader
        title={t('reports.title')}
        description={t('reports.description')}
        actions={
          <div className="flex gap-2 print:hidden">
            <Button variant="outline" onClick={() => downloadFile(reportCsvPath(kind, active), `${kind}.csv`).catch((e) => toast.error(errorMessage(t, e)))}>
              <Download size={15} strokeWidth={1.75} aria-hidden="true" />
              {t('reports.csv')}
            </Button>
            <Button variant="outline" onClick={() => window.print()}>
              <Printer size={15} strokeWidth={1.75} aria-hidden="true" />
              {t('reports.print')}
            </Button>
          </div>
        }
      />

      <div role="tablist" aria-label={t('reports.title')} className="mb-4 flex gap-1 overflow-x-auto rounded-xl bg-gray-100/80 p-1 print:hidden">
        {KINDS.map((k) => (
          <button key={k} type="button" role="tab" aria-selected={kind === k} onClick={() => setParams({ report: k }, { replace: true })}
            className={`focus-ring h-8 shrink-0 rounded-lg px-3 text-[13px] font-medium ${kind === k ? 'bg-white text-ink shadow-sm ring-1 ring-line' : 'text-muted hover:text-ink'}`}>
            {t(`reports.kinds.${k}`)}
          </button>
        ))}
      </div>

      <div className="mb-4 flex flex-wrap items-end gap-3 print:hidden">
        <Filter label={t('stock.branch')}>
          <select value={filters.branchId ?? ''} onChange={(e) => setFilters({ ...filters, branchId: e.target.value })} className="focus-ring h-9 rounded-lg border border-line px-3 text-[13px]">
            <option value="">{t('stock.allBranches')}</option>
            {branches.data?.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
          </select>
        </Filter>
        {(kind === 'stock-on-hand' || kind === 'valuation' || kind === 'low-stock') && (
          <Filter label={t('reports.category')}>
            <select value={filters.categoryId ?? ''} onChange={(e) => setFilters({ ...filters, categoryId: e.target.value })} className="focus-ring h-9 rounded-lg border border-line px-3 text-[13px]">
              <option value="">{t('items.allCategories')}</option>
              {categories.data?.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
          </Filter>
        )}
        {dated && (
          <>
            <Filter label={t('reports.from')}>
              <input type="date" value={filters.from} onChange={(e) => setFilters({ ...filters, from: e.target.value })} className="focus-ring h-9 rounded-lg border border-line px-3 text-[13px]" />
            </Filter>
            <Filter label={t('reports.to')}>
              <input type="date" value={filters.to} onChange={(e) => setFilters({ ...filters, to: e.target.value })} className="focus-ring h-9 rounded-lg border border-line px-3 text-[13px]" />
            </Filter>
          </>
        )}
      </div>

      <div className="hidden print:mb-3 print:block">
        <p className="text-base font-bold">{company.data?.name} — {t(`reports.kinds.${kind}`)}</p>
        {dated && <p className="text-xs">{t('reports.period', { from: active.from, to: active.to })}</p>}
      </div>

      {report.isError && <FormError message={errorMessage(t, report.error)} />}
      <div className="relative overflow-x-auto rounded-xl border border-line bg-white print:border-0">
        <table className="w-full min-w-[640px] text-[13px] print:min-w-0 print:text-[11px]">
          <thead className="border-b border-line bg-gray-50/60">
            <tr>
              {cols.map((c) => <th key={c.label} scope="col" className={`${thClass} ${c.end ? 'text-end' : ''}`}>{c.label}</th>)}
            </tr>
          </thead>
          <tbody className="divide-y divide-line">
            {report.isPending && <SkeletonRows cols={cols.length} />}
            {report.isSuccess && rows.length === 0 && (
              <tr><td colSpan={cols.length} className="px-3 py-8 text-center text-xs text-muted">{t('reports.empty')}</td></tr>
            )}
            {rows.map((r, i) => (
              <tr key={i}>
                {cols.map((c) => <td key={c.label} className={`${tdClass} ${c.end ? 'text-end tabular-nums' : ''}`}>{c.value(r)}</td>)}
              </tr>
            ))}
          </tbody>
          {hasTotals && rows.length > 0 && (
            <tfoot className="border-t-2 border-line font-semibold">
              <tr>
                {cols.map((c, i) => (
                  <td key={c.label} className={`${tdClass} ${c.end ? 'text-end tabular-nums' : ''}`}>{c.total ? c.total(rows) : i === 0 ? t('reports.total') : ''}</td>
                ))}
              </tr>
            </tfoot>
          )}
        </table>
      </div>
      {rows.length >= 10000 && <p className="mt-2 text-xs text-amber-700">{t('reports.truncated')}</p>}
    </section>
  )
}

function ItemCell({ code, name }: { code: string; name: string }) {
  return (
    <>
      <span className="font-medium text-ink">{name}</span>
      <span className="ms-2 text-[11px] text-muted" dir="ltr">{code}</span>
    </>
  )
}

function Filter({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <label className="flex flex-col gap-1 text-[11px] font-medium text-muted">
      {label}
      {children}
    </label>
  )
}
