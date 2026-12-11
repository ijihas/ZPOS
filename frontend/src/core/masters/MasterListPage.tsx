// Master lists (company, branch, supplier, category, stock location) from the server, with search, status filter and
// an add/edit dialog. Companies are added on the company-creation page.
import { useMemo, useState } from 'react'
import { FileText, Plus, Search } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useNavigate, useParams } from 'react-router'
import { useCurrentCompany } from '@/core/dashboard/hooks/useDashboard'
import { Button } from '@/shared/ui'
import { isMasterKey, useMasterRows, type MasterKey, type MasterRecord, type MasterRow, type MasterStatus } from './api'
import { MasterDialog } from './MasterDialog'

/** Column keys per master (labels in masters.json → columns). Status is always last. */
const columnsOf: Record<MasterKey, string[]> = {
  company: ['code', 'companyName', 'vatNumber', 'status'],
  branch: ['code', 'branchName', 'company', 'location', 'status'],
  supplier: ['code', 'supplierName', 'contact', 'phone', 'status'],
  category: ['categoryName', 'parentCategory', 'itemCount', 'status'],
  'stock-location': ['code', 'locationName', 'branch', 'type', 'status'],
}

const dash = (v: string | null | undefined) => (v && v.trim() ? v : '—')

export default function MasterListPage() {
  const { t } = useTranslation('masters')
  const navigate = useNavigate()
  const { masterType } = useParams()
  const [query, setQuery] = useState('')
  const [status, setStatus] = useState<'All' | MasterStatus>('All')
  const [editing, setEditing] = useState<{ row: MasterRow | null } | null>(null)
  const master = isMasterKey(masterType) ? masterType : undefined
  const rows = useMasterRows(master)
  const company = useCurrentCompany().data

  const cells = (r: MasterRow): string[] => {
    switch (r.kind) {
      case 'company': return [r.row.code, r.row.name, dash(r.row.taxRegistrationNo)]
      case 'branch': return [r.row.code, r.row.name, company?.name ?? '—', dash(r.row.address)]
      case 'supplier': return [r.row.code, r.row.name, dash(r.row.contactPerson), dash(r.row.phone)]
      case 'category': return [r.row.name, dash(r.row.parentName), String(r.row.itemCount)]
      case 'stock-location': return [r.row.code, r.row.name, r.row.branchName, t(`locationTypes.${r.row.type}`)]
    }
  }

  const all = useMemo(() => rows.data ?? [], [rows.data])
  const filtered = useMemo(() => all.filter((item: MasterRecord) =>
    (status === 'All' || item.status === status)
    && `${item.code} ${item.name}`.toLowerCase().includes(query.toLowerCase()),
  ), [all, query, status])

  if (!master) {
    return <p role="alert" className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">{t('unknown')}</p>
  }

  const name = t(`types.${master}.name`)
  const plural = t(`types.${master}.plural`)
  const columns = columnsOf[master]
  const add = () => (master === 'company' ? navigate('/companies/new') : setEditing({ row: null }))
  const open = (item: MasterRecord) => { if (item.raw.kind !== 'company') setEditing({ row: item.raw }) }

  return <div className="mx-auto max-w-[1500px] space-y-5">
    <header className="flex flex-wrap items-center justify-between gap-4">
      <div>
        <p className="text-xs text-slate-500">{t('breadcrumb')}</p>
        <h1 className="mt-1 text-2xl font-bold tracking-tight text-slate-900">{plural}</h1>
        <p className="mt-1 text-sm text-slate-500">{t('description', { plural: plural.toLowerCase() })}</p>
      </div>
      <Button size="sm" onClick={add}><Plus size={15} /> {t('add', { name })}</Button>
    </header>

    <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-4 py-3">
        <div><h2 className="text-base font-semibold text-slate-900">{t('all', { plural })}</h2><p className="mt-0.5 text-xs text-slate-500">{t('records', { count: filtered.length })}</p></div>
        <div className="flex flex-wrap items-center gap-2">
          <label className="relative">
            <Search size={15} className="absolute start-3 top-1/2 -translate-y-1/2 text-slate-400" />
            <input value={query} onChange={event => setQuery(event.target.value)} placeholder={t('search', { name: name.toLowerCase() })} className="h-8 w-56 rounded-lg border border-slate-300 ps-9 pe-3 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100" />
          </label>
          <select aria-label={t('statusFilter', { plural: plural.toLowerCase() })} value={status} onChange={event => setStatus(event.target.value as 'All' | MasterStatus)} className="h-8 rounded-lg border border-slate-300 bg-white px-2 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100">
            <option value="All">{t('allStatuses')}</option><option value="Active">{t('status.Active')}</option><option value="Inactive">{t('status.Inactive')}</option>
          </select>
        </div>
      </div>
      <div className="overflow-x-auto">
        <table className="w-full min-w-[800px] text-start text-sm">
          <thead className="bg-slate-100 text-[11px] font-semibold uppercase tracking-wide text-slate-600"><tr>{columns.map(column => <th key={column} className="px-4 py-2.5 text-start">{t(`columns.${column}`)}</th>)}</tr></thead>
          <tbody>
            {rows.isPending && <tr><td colSpan={columns.length} className="px-4 py-12 text-center text-sm text-slate-500">{t('loading')}</td></tr>}
            {rows.isError && <tr><td colSpan={columns.length} className="px-4 py-12 text-center text-sm text-red-600">{rows.error instanceof Error ? rows.error.message : t('error')}</td></tr>}
            {filtered.map(item => (
              <tr key={item.id} onClick={() => open(item)} className={`border-t border-slate-100 ${item.raw.kind === 'company' ? '' : 'cursor-pointer hover:bg-slate-50'}`}>
                {cells(item.raw).map((cell, i) => <td key={i} className={`px-4 py-2.5 text-slate-700 ${i === 0 ? 'font-medium text-slate-900' : ''}`}>{cell}</td>)}
                <td className="px-4 py-2.5"><span className={`rounded-md px-2 py-1 text-[11px] font-medium ${item.status === 'Active' ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-500'}`}>{t(`status.${item.status}`)}</span></td>
              </tr>
            ))}
            {rows.isSuccess && filtered.length === 0 && <tr><td colSpan={columns.length} className="px-4 py-12 text-center text-sm text-slate-500"><FileText size={22} className="mx-auto mb-2 text-slate-400" />{all.length === 0 ? t('empty', { plural: plural.toLowerCase() }) : t('noMatches')}</td></tr>}
          </tbody>
        </table>
      </div>
      <div className="flex items-center justify-between border-t border-slate-200 px-4 py-2.5 text-xs text-slate-500"><span>{t('showing', { shown: filtered.length, total: all.length })}</span></div>
    </section>

    {editing && master !== 'company' && <MasterDialog master={master} row={editing.row} onClose={() => setEditing(null)} />}
  </div>
}
