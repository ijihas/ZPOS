// Stock: what is on hand per branch (quantity, average cost, value), transfers between branches, adjustments (damage,
// expiry, count corrections…) and opening stock, typed or imported from a CSV file (code, quantity, unit cost).
import { ArrowLeftRight, Boxes, FileUp, Plus, Search, SlidersHorizontal } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate, useSearchParams } from 'react-router'
import { useBranches } from '@/core/settings/api'
import { isApiError } from '@/shared/api/client'
import { usePermission, useSession } from '@/shared/api/session'
import { errorMessage } from '@/shared/forms'
import { Button, FormError, PageHeader, Spinner, useToast } from '@/shared/ui'
import { useAdjustments, useOpeningStock, useReport, useTransfers, type StockOnHandRow } from '../api'
import { StatusPill } from '../components/common'
import { tdClass, thClass, useFormat } from '../components/format'
import { SimpleTable, SkeletonRows } from '../components/SimpleTable'

type Tab = 'onhand' | 'transfers' | 'adjustments' | 'opening'

export default function StockPage() {
  const { t } = useTranslation('inventory')
  const [params, setParams] = useSearchParams()
  const canTransfer = usePermission('inventory.stock.transfer')
  const canAdjust = usePermission('inventory.stock.adjust')
  const canReport = usePermission('inventory.reports.view')
  const tabs = ([
    ['onhand', canReport],
    ['transfers', canTransfer],
    ['adjustments', canAdjust],
    ['opening', canAdjust],
  ] as const).filter(([, allowed]) => allowed).map(([k]) => k)
  const requested = params.get('tab') as Tab | null
  const tab: Tab = requested && tabs.includes(requested) ? requested : tabs[0]

  return (
    <section>
      <PageHeader title={t('stock.title')} description={t('stock.description')} />
      <div role="tablist" aria-label={t('stock.title')} className="mb-4 flex gap-1 overflow-x-auto rounded-xl bg-gray-100/80 p-1">
        {tabs.map((k) => (
          <button
            key={k}
            type="button"
            role="tab"
            aria-selected={tab === k}
            onClick={() => setParams({ tab: k }, { replace: true })}
            className={`focus-ring h-8 shrink-0 rounded-lg px-3 text-[13px] font-medium ${tab === k ? 'bg-white text-ink shadow-sm ring-1 ring-line' : 'text-muted hover:text-ink'}`}
          >
            {t(`stock.tabs.${k}`)}
          </button>
        ))}
      </div>
      {tab === 'onhand' && <OnHand />}
      {tab === 'transfers' && <Transfers />}
      {tab === 'adjustments' && <Adjustments />}
      {tab === 'opening' && <OpeningStock />}
    </section>
  )
}

function OnHand() {
  const { t } = useTranslation('inventory')
  const f = useFormat()
  const branches = useBranches()
  const [branchId, setBranchId] = useState('')
  const [draft, setDraft] = useState('')
  const [search, setSearch] = useState('')
  useEffect(() => {
    const timer = setTimeout(() => setSearch(draft.trim()), 250)
    return () => clearTimeout(timer)
  }, [draft])
  const report = useReport<StockOnHandRow>('stock-on-hand', { branchId: branchId || undefined, search: search || undefined })
  const rows = report.data ?? []
  const total = rows.reduce((s, r) => s + r.value, 0)

  return (
    <div className="rounded-xl border border-line bg-white">
      <div className="flex flex-col gap-2 border-b border-line p-3 sm:flex-row sm:items-center">
        <div className="relative flex-1 sm:max-w-xs">
          <Search size={16} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute start-3 top-1/2 -translate-y-1/2 text-muted" />
          <input type="search" value={draft} onChange={(e) => setDraft(e.target.value)} placeholder={t('items.searchPlaceholder')} aria-label={t('items.search')}
            className="focus-ring h-9 w-full rounded-lg border border-line ps-9 pe-3 text-[13px]" />
        </div>
        <select value={branchId} onChange={(e) => setBranchId(e.target.value)} aria-label={t('stock.branch')} className="focus-ring h-9 rounded-lg border border-line px-3 text-[13px]">
          <option value="">{t('stock.allBranches')}</option>
          {branches.data?.map((b) => (
            <option key={b.id} value={b.id}>{b.name}</option>
          ))}
        </select>
        <span className="text-xs text-muted sm:ms-auto">{t('stock.totalValue', { value: f.money(total) })}</span>
      </div>
      {report.isError && <div className="p-3"><FormError message={errorMessage(t, report.error)} /></div>}
      <div className="relative overflow-x-auto">
        <table className="w-full min-w-[720px] text-[13px]">
          <thead className="border-b border-line bg-gray-50/60">
            <tr>
              <th scope="col" className={thClass}>{t('items.name')}</th>
              <th scope="col" className={thClass}>{t('stock.branch')}</th>
              <th scope="col" className={`${thClass} text-end`}>{t('stock.quantity')}</th>
              <th scope="col" className={`${thClass} text-end`}>{t('stock.averageCost')}</th>
              <th scope="col" className={`${thClass} text-end`}>{t('stock.value')}</th>
              <th scope="col" className={thClass}>{t('items.status')}</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-line">
            {report.isPending && <SkeletonRows cols={6} />}
            {report.isSuccess && rows.length === 0 && (
              <tr><td colSpan={6} className="px-3 py-8 text-center text-xs text-muted"><Boxes size={18} className="mx-auto mb-1" aria-hidden="true" />{t('stock.empty')}</td></tr>
            )}
            {rows.map((r) => (
              <tr key={`${r.itemId}-${r.branchName}`}>
                <td className={tdClass}>
                  <span className="font-medium text-ink">{r.name}</span>
                  <span className="ms-2 text-[11px] text-muted" dir="ltr">{r.code}</span>
                </td>
                <td className={`${tdClass} text-muted`}>{r.branchName}</td>
                <td className={`${tdClass} text-end tabular-nums ${r.quantity < 0 ? 'text-red-600' : ''}`} dir="ltr">{f.qty(r.quantity)} {r.unit}</td>
                <td className={`${tdClass} text-end tabular-nums`} dir="ltr">{f.cost(r.averageCost)}</td>
                <td className={`${tdClass} text-end font-medium tabular-nums`} dir="ltr">{f.money(r.value)}</td>
                <td className={tdClass}><StatusPill status={r.state} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}

function Transfers() {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const f = useFormat()
  const list = useTransfers()
  return (
    <div className="space-y-3">
      <div className="flex justify-end">
        <Button onClick={() => navigate('/inventory/stock/transfers/new')}>
          <ArrowLeftRight size={15} strokeWidth={1.75} aria-hidden="true" />
          {t('stockDocs.newTransfer')}
        </Button>
      </div>
      <SimpleTable
        loading={list.isPending}
        empty={list.data?.length === 0 ? t('stockDocs.noTransfers') : null}
        head={[t('purchases.number'), t('purchases.date'), t('stockDocs.route'), t('stockDocs.lines'), t('stock.value'), t('purchases.status')]}
        endColumns={[3, 4]}
        rows={(list.data ?? []).map((d) => ({
          key: d.id,
          onOpen: () => navigate(`/inventory/stock/transfers/${d.id}`),
          cells: [d.number, f.date(d.date), d.description, d.lineCount, f.money(d.totalValue), <StatusPill key="s" status={d.status} />],
        }))}
      />
    </div>
  )
}

function Adjustments() {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const f = useFormat()
  const list = useAdjustments()
  return (
    <div className="space-y-3">
      <div className="flex justify-end">
        <Button onClick={() => navigate('/inventory/stock/adjustments/new')}>
          <SlidersHorizontal size={15} strokeWidth={1.75} aria-hidden="true" />
          {t('stockDocs.newAdjustment')}
        </Button>
      </div>
      <SimpleTable
        loading={list.isPending}
        empty={list.data?.length === 0 ? t('stockDocs.noAdjustments') : null}
        head={[t('purchases.number'), t('purchases.date'), t('stockDocs.branchReason'), t('stockDocs.lines'), t('stock.value'), t('purchases.status')]}
        endColumns={[3, 4]}
        rows={(list.data ?? []).map((d) => ({
          key: d.id,
          onOpen: () => navigate(`/inventory/stock/adjustments/${d.id}`),
          cells: [d.number, f.date(d.date), d.description.replace(/ · (\w+)$/, (_, r: string) => ` · ${t(`reasons.${r}`, { defaultValue: r })}`), d.lineCount, f.money(d.totalValue),
            <StatusPill key="s" status={d.status} />],
        }))}
      />
    </div>
  )
}

/** CSV: code,quantity,unit cost (a header row is skipped). Comma or semicolon separated. */
function parseCsv(text: string) {
  const rows: { itemCode: string; quantity: number; unitCost: number; line: number }[] = []
  const bad: number[] = []
  text.replace(/^﻿/, '').split(/\r?\n/).forEach((raw, i) => {
    const cells = raw.split(/[;,\t]/).map((c) => c.trim().replace(/^"|"$/g, ''))
    if (!cells[0]) return
    const quantity = Number(cells[1])
    const unitCost = Number(cells[2] ?? 0)
    if (i === 0 && Number.isNaN(quantity)) return // header
    if (!Number.isFinite(quantity) || quantity <= 0 || !Number.isFinite(unitCost) || unitCost < 0) bad.push(i + 1)
    else rows.push({ itemCode: cells[0], quantity, unitCost, line: i + 1 })
  })
  return { rows, bad }
}

function OpeningStock() {
  const { t } = useTranslation('inventory')
  const toast = useToast()
  const f = useFormat()
  const session = useSession()
  const branches = useBranches()
  const opening = useOpeningStock()
  const [branchId, setBranchId] = useState(session?.branchId ?? '')
  const [parsed, setParsed] = useState<ReturnType<typeof parseCsv> | null>(null)
  const [serverErrors, setServerErrors] = useState<string[]>([])

  const onFile = async (file: File | undefined) => {
    setServerErrors([])
    if (!file) return
    if (file.size > 2 * 1024 * 1024) return toast.error(t('opening.tooLarge'))
    setParsed(parseCsv(await file.text()))
  }

  const record = () =>
    parsed &&
    opening.mutate(
      { branchId: branchId || undefined, lines: parsed.rows.map(({ itemCode, quantity, unitCost }) => ({ itemCode, quantity, unitCost })) },
      {
        onSuccess: (r) => {
          toast.success(t('opening.done', { count: r.lines, value: f.money(r.value) }))
          setParsed(null)
        },
        onError: (e) => {
          if (isApiError(e) && e.problem.errors)
            setServerErrors(
              Object.entries(e.problem.errors).map(([field, m]) => {
                const index = /^lines\[(\d+)\]/.exec(field)
                return index ? t('opening.lineError', { line: parsed.rows[Number(index[1])]?.line ?? '?', code: parsed.rows[Number(index[1])]?.itemCode ?? '', message: m[0] }) : m[0]
              }),
            )
          else toast.error(errorMessage(t, e))
        },
      },
    )

  return (
    <div className="space-y-4 rounded-xl border border-line bg-white p-5">
      <div>
        <h2 className="text-[13px] font-semibold text-ink">{t('opening.title')}</h2>
        <p className="mt-1 text-xs text-muted">{t('opening.description')}</p>
      </div>
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-[240px_1fr] sm:items-end">
        <label className="block">
          <span className="text-[13px] font-medium text-ink">{t('stock.branch')}</span>
          <select value={branchId} onChange={(e) => setBranchId(e.target.value)} className="focus-ring mt-1.5 h-9 w-full rounded-lg border border-line px-3 text-[13px]">
            <option value="">{t('opening.myBranch')}</option>
            {branches.data?.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
          </select>
        </label>
        <label className="focus-ring flex h-9 w-fit cursor-pointer items-center gap-2 rounded-lg border border-line px-3 text-[13px] font-medium text-ink hover:bg-gray-50">
          <FileUp size={15} strokeWidth={1.75} aria-hidden="true" />
          {t('opening.chooseFile')}
          <input type="file" accept=".csv,text/csv" className="sr-only" onChange={(e) => (void onFile(e.target.files?.[0]), (e.target.value = ''))} />
        </label>
      </div>
      <p className="rounded-lg bg-gray-50 px-3 py-2 text-xs text-muted">
        {t('opening.format')} <code dir="ltr" className="text-ink">PRD-000001,24,12.50</code>
      </p>
      {parsed && (
        <div className="space-y-2">
          <p className="text-[13px] text-ink">{t('opening.preview', { count: parsed.rows.length, value: f.money(parsed.rows.reduce((s, r) => s + r.quantity * r.unitCost, 0)) })}</p>
          {parsed.bad.length > 0 && <p className="text-xs text-amber-700">{t('opening.skipped', { lines: parsed.bad.join(', ') })}</p>}
          {serverErrors.map((e) => <p key={e} className="text-xs text-red-600">{e}</p>)}
          <div className="flex gap-2">
            <Button onClick={record} disabled={parsed.rows.length === 0 || opening.isPending}>
              {opening.isPending ? <Spinner /> : <Plus size={15} strokeWidth={2} aria-hidden="true" />}
              {t('opening.record')}
            </Button>
            <Button variant="outline" onClick={() => setParsed(null)}>{t('actions.cancel', { ns: 'common' })}</Button>
          </div>
        </div>
      )}
    </div>
  )
}
