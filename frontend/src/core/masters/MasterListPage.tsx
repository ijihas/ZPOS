import { useMemo, useState } from 'react'
import { FileText, Plus, Search } from 'lucide-react'
import { useParams } from 'react-router'
import { Button } from '@/shared/ui'

const masterTypes = [
  { key: 'company', name: 'Company', plural: 'Companies', columns: ['Code', 'Company Name', 'VAT Number', 'Status'] },
  { key: 'branch', name: 'Branch', plural: 'Branches', columns: ['Code', 'Branch Name', 'Company', 'Location', 'Status'] },
  { key: 'supplier', name: 'Supplier', plural: 'Suppliers', columns: ['Code', 'Supplier Name', 'Contact', 'Phone', 'Status'] },
  { key: 'category', name: 'Category', plural: 'Categories', columns: ['Category Name', 'Parent Category', 'Item Count', 'Status'] },
  { key: 'stock-location', name: 'Stock Location', plural: 'Stock Locations', columns: ['Code', 'Location Name', 'Branch', 'Type', 'Status'] },
] as const

type MasterStatus = 'Active' | 'Inactive'
type MasterRecord = {
  id: string
  name: string
  code: string
  status: MasterStatus
}

const noRecords: MasterRecord[] = []

export default function MasterListPage() {
  const { masterType } = useParams()
  const [query, setQuery] = useState('')
  const [status, setStatus] = useState<'All' | MasterStatus>('All')
  const master = masterTypes.find(item => item.key === masterType)
  const filtered = useMemo(() => noRecords.filter(item =>
    (status === 'All' || item.status === status)
    && `${item.code} ${item.name}`.toLowerCase().includes(query.toLowerCase()),
  ), [query, status])

  if (!master) {
    return <p role="alert" className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">Unknown master type.</p>
  }

  return <div className="mx-auto max-w-[1500px] space-y-5">
    <header className="flex flex-wrap items-center justify-between gap-4">
      <div>
        <p className="text-xs text-slate-500">Master</p>
        <h1 className="mt-1 text-2xl font-bold tracking-tight text-slate-900">{master.plural}</h1>
        <p className="mt-1 text-sm text-slate-500">View and manage {master.plural.toLowerCase()}.</p>
      </div>
      <Button size="sm" disabled title={`${master.name} creation is not connected yet.`}><Plus size={15} /> Add {master.name}</Button>
    </header>

    <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-4 py-3">
        <div><h2 className="text-base font-semibold text-slate-900">All {master.plural}</h2><p className="mt-0.5 text-xs text-slate-500">{filtered.length} records</p></div>
        <div className="flex flex-wrap items-center gap-2">
          <label className="relative">
            <Search size={15} className="absolute start-3 top-1/2 -translate-y-1/2 text-slate-400" />
            <input value={query} onChange={event => setQuery(event.target.value)} placeholder={`Search ${master.name.toLowerCase()}`} className="h-8 w-56 rounded-lg border border-slate-300 ps-9 pe-3 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100" />
          </label>
          <select aria-label={`Filter ${master.plural.toLowerCase()} by status`} value={status} onChange={event => setStatus(event.target.value as 'All' | MasterStatus)} className="h-8 rounded-lg border border-slate-300 bg-white px-2 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100">
            <option value="All">All statuses</option><option value="Active">Active</option><option value="Inactive">Inactive</option>
          </select>
        </div>
      </div>
      <div className="overflow-x-auto">
        <table className="w-full min-w-[800px] text-left text-sm">
          <thead className="bg-slate-100 text-[11px] font-semibold uppercase tracking-wide text-slate-600"><tr>{master.columns.map(column => <th key={column} className="px-4 py-2.5">{column}</th>)}</tr></thead>
          <tbody>
            {filtered.length === 0 && <tr><td colSpan={master.columns.length} className="px-4 py-12 text-center text-sm text-slate-500"><FileText size={22} className="mx-auto mb-2 text-slate-400" />No {master.plural.toLowerCase()} to display. Master data is not connected yet.</td></tr>}
          </tbody>
        </table>
      </div>
      <div className="flex items-center justify-between border-t border-slate-200 px-4 py-2.5 text-xs text-slate-500"><span>Showing {filtered.length} of {noRecords.length} records</span></div>
    </section>
  </div>
}
