import { useEffect, useMemo, useState, type FormEvent } from 'react'
import { FileText, Filter, Pencil, Plus, Search, Trash2, X } from 'lucide-react'
import { Button } from '@/shared/ui'
import { ApiError, api } from '@/shared/api/client'

type VoucherTypeOption = { type: string; name: string; prefix: string }
type FinancialYearOption = { id: string; name: string; startDate: string; endDate: string; isActive: boolean; isDefault: boolean; isClosed: boolean }
type BranchOption = { id: string; name: string; code: string | null; isHeadOffice: boolean }
type VoucherSeries = {
  id: string
  branchId: string
  branchName: string
  branchCode: string | null
  financialYearId: string
  financialYearName: string
  voucherType: string
  voucherTypeName: string
  seriesName: string
  prefix: string
  suffix: string | null
  startingNumber: number
  currentNumber: number
  nextNumber: number
  numberLength: number
  isDefault: boolean
  autoGenerateNumber: boolean
  isActive: boolean
}
type SeriesForm = {
  id?: string
  branchId: string
  voucherType: string
  seriesName: string
  prefix: string
  suffix: string
  startingNumber: number
  numberLength: number
  isDefault: boolean
  autoGenerateNumber: boolean
  isActive: boolean
}
type SeriesTab = 'All' | 'Active' | 'Inactive'

const emptyForm = (branchId: string, voucherType: string, prefix: string): SeriesForm => ({
  branchId,
  voucherType,
  seriesName: 'Default',
  prefix,
  suffix: '',
  startingNumber: 1,
  numberLength: 7,
  isDefault: true,
  autoGenerateNumber: true,
  isActive: true,
})

const errorMessage = (error: unknown) => {
  if (error instanceof ApiError) {
    if (error.body && typeof error.body === 'object') {
      const body = error.body as { detail?: unknown; title?: unknown; message?: unknown; errors?: Record<string, string[]> }
      if (typeof body.detail === 'string') return body.detail
      if (typeof body.message === 'string') return body.message
      if (typeof body.title === 'string') return body.title
      if (body.errors) return Object.values(body.errors).flat().join(' ')
    }
    return `The request failed (${error.status}).`
  }
  return error instanceof Error ? error.message : 'An unexpected error occurred.'
}

const dateRange = (year: FinancialYearOption) => `${year.startDate} – ${year.endDate}`
const inputClass = 'mt-1 h-9 w-full rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100'

export default function VoucherSeriesMasterPage() {
  const [years, setYears] = useState<FinancialYearOption[]>([])
  const [branches, setBranches] = useState<BranchOption[]>([])
  const [voucherTypes, setVoucherTypes] = useState<VoucherTypeOption[]>([])
  const [series, setSeries] = useState<VoucherSeries[]>([])
  const [selectedYearId, setSelectedYearId] = useState('')
  const [voucherTypeFilter, setVoucherTypeFilter] = useState('')
  const [appliedVoucherType, setAppliedVoucherType] = useState('')
  const [search, setSearch] = useState('')
  const [appliedSearch, setAppliedSearch] = useState('')
  const [tab, setTab] = useState<SeriesTab>('All')
  const [loadingMetadata, setLoadingMetadata] = useState(true)
  const [loadingSeries, setLoadingSeries] = useState(false)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [actionError, setActionError] = useState('')
  const [drawer, setDrawer] = useState<SeriesForm | null>(null)
  const [refresh, setRefresh] = useState(0)

  useEffect(() => {
    let active = true
    setLoadingMetadata(true)
    Promise.all([
      api.get<FinancialYearOption[]>('/financial-years'),
      api.get<BranchOption[]>('/branches'),
      api.get<VoucherTypeOption[]>('/voucher-series/types'),
    ]).then(([financialYears, availableBranches, availableVoucherTypes]) => {
      if (!active) return
      setYears(financialYears)
      setBranches(availableBranches)
      setVoucherTypes(availableVoucherTypes)
      setSelectedYearId(current => current || financialYears.find(year => year.isDefault)?.id || financialYears.find(year => year.isActive)?.id || financialYears[0]?.id || '')
      setError('')
    }).catch(reason => {
      if (active) setError(errorMessage(reason))
    }).finally(() => {
      if (active) setLoadingMetadata(false)
    })
    return () => { active = false }
  }, [])

  useEffect(() => {
    let active = true
    if (!selectedYearId) {
      setSeries([])
      setLoadingSeries(false)
      return () => { active = false }
    }
    setLoadingSeries(true)
    api.get<VoucherSeries[]>(`/voucher-series?financialYearId=${encodeURIComponent(selectedYearId)}`)
      .then(rows => {
        if (active) {
          setSeries(rows)
          setError('')
        }
      })
      .catch(reason => {
        if (active) setError(errorMessage(reason))
      })
      .finally(() => {
        if (active) setLoadingSeries(false)
      })
    return () => { active = false }
  }, [selectedYearId, refresh])

  const selectedYear = years.find(year => year.id === selectedYearId)
  const filteredSeries = useMemo(() => series.filter(item =>
    (tab === 'All' || (tab === 'Active' ? item.isActive : !item.isActive))
    && (!appliedVoucherType || item.voucherType === appliedVoucherType)
    && `${item.seriesName} ${item.prefix}`.toLowerCase().includes(appliedSearch.toLowerCase()),
  ), [series, tab, appliedVoucherType, appliedSearch])

  const startAdd = () => {
    setActionError('')
    const firstType = voucherTypes[0]
    const firstBranch = branches[0]
    if (!selectedYearId || !firstType || !firstBranch) {
      setActionError('A financial year, branch, and voucher type are required before adding a series.')
      return
    }
    setDrawer(emptyForm(firstBranch.id, firstType.type, firstType.prefix))
  }

  const startEdit = (item: VoucherSeries) => {
    setActionError('')
    setDrawer({
      id: item.id,
      branchId: item.branchId,
      voucherType: item.voucherType,
      seriesName: item.seriesName,
      prefix: item.prefix,
      suffix: item.suffix ?? '',
      startingNumber: item.startingNumber,
      numberLength: item.numberLength,
      isDefault: item.isDefault,
      autoGenerateNumber: item.autoGenerateNumber,
      isActive: item.isActive,
    })
  }

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!drawer || !selectedYearId) return
    setSaving(true)
    setActionError('')
    const { id, ...form } = drawer
    const payload = { ...form, financialYearId: selectedYearId, suffix: form.suffix || null }
    try {
      if (id) await api.put(`/voucher-series/${encodeURIComponent(id)}`, payload)
      else await api.post('/voucher-series', payload)
      setDrawer(null)
      setRefresh(value => value + 1)
    } catch (reason) {
      setActionError(errorMessage(reason))
    } finally {
      setSaving(false)
    }
  }

  const deleteSeries = async (item: VoucherSeries) => {
    if (!window.confirm(`Delete series "${item.seriesName}" (${item.prefix})?`)) return
    setActionError('')
    try {
      await api.delete(`/voucher-series/${encodeURIComponent(item.id)}`)
      setRefresh(value => value + 1)
    } catch (reason) {
      setActionError(errorMessage(reason))
    }
  }

  if (loadingMetadata) return <p role="status" className="p-6 text-sm text-slate-500">Loading voucher series setup…</p>

  return <div className="mx-auto max-w-[1600px] space-y-5">
    <header className="flex flex-wrap items-end justify-between gap-4">
      <div>
        <p className="text-xs text-slate-500">Tools / Numbering</p>
        <h1 className="mt-1 text-2xl font-bold tracking-tight text-slate-900">Voucher Series Master</h1>
      </div>
      <Button size="sm" onClick={startAdd} disabled={!selectedYearId || branches.length === 0 || voucherTypes.length === 0}><Plus size={15} /> Add Series</Button>
    </header>

    {error && <p role="alert" className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">{error}</p>}
    {actionError && <p role="alert" className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">{actionError}</p>}

    <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4">
        <label className="min-w-[180px] flex-1 text-xs font-medium text-slate-600">Voucher Type
          <select value={voucherTypeFilter} onChange={event => setVoucherTypeFilter(event.target.value)} className={inputClass}>
            <option value="">All Voucher Types</option>
            {voucherTypes.map(type => <option key={type.type} value={type.type}>{type.name}</option>)}
          </select>
        </label>
        <label className="min-w-[200px] flex-1 text-xs font-medium text-slate-600">Financial Year
          <select value={selectedYearId} onChange={event => setSelectedYearId(event.target.value)} className={inputClass}>
            <option value="">Select Financial Year</option>
            {years.map(year => <option key={year.id} value={year.id}>{year.name} ({dateRange(year)}){year.isActive ? ' — Active' : ''}</option>)}
          </select>
        </label>
        <label className="min-w-[200px] flex-[2] text-xs font-medium text-slate-600">Search by series name or prefix
          <span className="relative block"><Search size={15} className="absolute start-3 top-1/2 -translate-y-1/2 text-slate-400" />
            <input value={search} onChange={event => setSearch(event.target.value)} onKeyDown={event => { if (event.key === 'Enter') { setAppliedSearch(search); setAppliedVoucherType(voucherTypeFilter) } }} placeholder="Search series name or prefix" className="mt-1 h-9 w-full rounded-lg border border-slate-300 bg-white ps-9 pe-3 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100" />
          </span>
        </label>
        <Button size="sm" variant="outline" onClick={() => { setAppliedSearch(search); setAppliedVoucherType(voucherTypeFilter) }}><Filter size={14} /> Filter</Button>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-4 pt-3">
        <div role="tablist" aria-label="Voucher series status" className="flex gap-5">
          {(['All', 'Active', 'Inactive'] as const).map(item => <button key={item} type="button" role="tab" aria-selected={tab === item} onClick={() => setTab(item)} className={`border-b-2 px-1 pb-2.5 text-sm font-medium ${tab === item ? 'border-blue-600 text-blue-700' : 'border-transparent text-slate-500 hover:text-slate-800'}`}>{item} Series{item === 'All' ? ` (${series.length})` : ''}</button>)}
        </div>
        {selectedYear && <span className="pb-2.5 text-xs text-slate-500">{selectedYear.name}</span>}
      </div>

      {!selectedYearId && <div role="status" className="p-10 text-center text-sm text-slate-500">No financial years are configured for this company. Enter financial-year dates during company setup or create a financial year before managing series.</div>}
      {selectedYearId && <div className="overflow-x-auto">
        <table className="w-full min-w-[1250px] text-left text-xs">
          <thead className="bg-slate-100 text-[10px] font-semibold uppercase tracking-wide text-slate-600"><tr>
            {['#', 'Branch', 'Voucher Type', 'Series Name', 'Prefix', 'Starting Number', 'Current / Next Number', 'Number Length', 'Default', 'Active', 'Actions'].map((column, index) => <th key={column} className={`whitespace-nowrap px-3 py-3 ${index >= 5 && index <= 7 ? 'text-right' : ''}`}>{column}</th>)}
          </tr></thead>
          <tbody className="divide-y divide-slate-200">
            {loadingSeries && <tr><td colSpan={11} className="px-4 py-10 text-center text-slate-500">Loading series…</td></tr>}
            {!loadingSeries && filteredSeries.map((item, index) => <tr key={item.id} className="hover:bg-slate-50/70">
              <td className="px-3 py-3 text-slate-500">{index + 1}</td>
              <td className="px-3 py-3 font-medium text-slate-800">{item.branchCode ? `${item.branchCode} — ` : ''}{item.branchName}</td>
              <td className="px-3 py-3">{item.voucherTypeName}</td>
              <td className="px-3 py-3 font-medium text-slate-900">{item.seriesName}</td>
              <td className="px-3 py-3 font-semibold text-slate-700">{item.prefix}{item.suffix}</td>
              <td className="px-3 py-3 text-right tabular-nums">{item.startingNumber}</td>
              <td className="px-3 py-3 text-right tabular-nums">{item.currentNumber} / {item.nextNumber}</td>
              <td className="px-3 py-3 text-right tabular-nums">{item.numberLength}</td>
              <td className="px-3 py-3">{item.isDefault ? <span className="rounded-full bg-blue-50 px-2 py-1 text-[10px] font-medium text-blue-700">Default</span> : '—'}</td>
              <td className="px-3 py-3"><span className={`rounded-full px-2 py-1 text-[10px] font-medium ${item.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-600'}`}>{item.isActive ? 'Active' : 'Inactive'}</span></td>
              <td className="px-3 py-3"><div className="flex justify-end gap-1">
                <button type="button" aria-label={`Edit ${item.seriesName}`} title="Edit series" onClick={() => startEdit(item)} className="grid size-7 place-items-center rounded-md bg-blue-50 text-blue-700 hover:bg-blue-100"><Pencil size={14} /></button>
                <button type="button" aria-label={`Delete ${item.seriesName}`} title="Delete series" onClick={() => deleteSeries(item)} className="grid size-7 place-items-center rounded-md bg-red-50 text-red-700 hover:bg-red-100"><Trash2 size={14} /></button>
              </div></td>
            </tr>)}
            {!loadingSeries && filteredSeries.length === 0 && <tr><td colSpan={11} className="px-4 py-12 text-center text-sm text-slate-500"><FileText size={22} className="mx-auto mb-2 text-slate-400" />No series match the selected filters.</td></tr>}
          </tbody>
        </table>
      </div>}
      <div className="flex items-center justify-between border-t border-slate-200 px-4 py-2.5 text-xs text-slate-500"><span>Showing {filteredSeries.length} of {series.length} series</span></div>
    </section>

    {drawer && <div className="fixed inset-0 z-50 flex justify-end bg-slate-900/30" onMouseDown={event => { if (event.target === event.currentTarget && !saving) setDrawer(null) }}>
      <section role="dialog" aria-modal="true" aria-labelledby="voucher-series-drawer-title" className="flex h-full w-full max-w-xl flex-col bg-white shadow-2xl">
        <header className="flex items-center justify-between border-b border-slate-200 px-5 py-4">
          <div><h2 id="voucher-series-drawer-title" className="text-lg font-semibold text-slate-900">{drawer.id ? 'Edit Series' : 'Add Series'}</h2><p className="mt-0.5 text-xs text-slate-500">{selectedYear?.name ?? 'Financial year'}</p></div>
          <button type="button" aria-label="Close drawer" onClick={() => setDrawer(null)} disabled={saving} className="grid size-8 place-items-center rounded-md text-slate-500 hover:bg-slate-100"><X size={18} /></button>
        </header>
        <form onSubmit={submit} className="flex min-h-0 flex-1 flex-col">
          <div className="flex-1 space-y-4 overflow-y-auto p-5">
            {actionError && <p role="alert" className="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700">{actionError}</p>}
            <label className="block text-xs font-medium text-slate-600">Branch <span className="text-red-600">*</span>
              <select required value={drawer.branchId} onChange={event => setDrawer({ ...drawer, branchId: event.target.value })} className={inputClass}>{branches.map(branch => <option key={branch.id} value={branch.id}>{branch.code ? `${branch.code} — ` : ''}{branch.name}</option>)}</select>
            </label>
            <label className="block text-xs font-medium text-slate-600">Voucher Type <span className="text-red-600">*</span>
              <select required value={drawer.voucherType} onChange={event => setDrawer({ ...drawer, voucherType: event.target.value, prefix: voucherTypes.find(type => type.type === event.target.value)?.prefix ?? drawer.prefix })} className={inputClass}>{voucherTypes.map(type => <option key={type.type} value={type.type}>{type.name}</option>)}</select>
            </label>
            <label className="block text-xs font-medium text-slate-600">Series Name <span className="text-red-600">*</span>
              <input required maxLength={100} value={drawer.seriesName} onChange={event => setDrawer({ ...drawer, seriesName: event.target.value })} className={inputClass} />
            </label>
            <div className="grid grid-cols-2 gap-3">
              <label className="block text-xs font-medium text-slate-600">Prefix <span className="text-red-600">*</span>
                <input required maxLength={24} pattern="[A-Za-z0-9-]+" value={drawer.prefix} onChange={event => setDrawer({ ...drawer, prefix: event.target.value })} className={inputClass} />
              </label>
              <label className="block text-xs font-medium text-slate-600">Suffix
                <input maxLength={24} pattern="[A-Za-z0-9-]*" value={drawer.suffix} onChange={event => setDrawer({ ...drawer, suffix: event.target.value })} className={inputClass} />
              </label>
            </div>
            <div className="grid grid-cols-2 gap-3">
              <label className="block text-xs font-medium text-slate-600">Starting Number <span className="text-red-600">*</span>
                <input required type="number" min={1} max={9000000000000000} value={drawer.startingNumber} onChange={event => setDrawer({ ...drawer, startingNumber: Number(event.target.value) })} className={inputClass} />
              </label>
              <label className="block text-xs font-medium text-slate-600">Number Length
                <input required type="number" min={1} max={18} value={drawer.numberLength} onChange={event => setDrawer({ ...drawer, numberLength: Number(event.target.value) })} className={inputClass} />
              </label>
            </div>
            <label className="flex items-center gap-2 text-sm text-slate-700"><input type="checkbox" checked={drawer.isDefault} onChange={event => setDrawer({ ...drawer, isDefault: event.target.checked, isActive: event.target.checked ? true : drawer.isActive })} className="size-4 accent-blue-600" />Set as Default Series</label>
            <label className="flex items-center gap-2 text-sm text-slate-700"><input type="checkbox" checked={drawer.autoGenerateNumber} onChange={event => setDrawer({ ...drawer, autoGenerateNumber: event.target.checked })} className="size-4 accent-blue-600" />Auto Generate Number</label>
            <label className="flex items-center gap-2 text-sm text-slate-700"><input type="checkbox" checked={drawer.isActive} onChange={event => setDrawer({ ...drawer, isActive: event.target.checked, isDefault: event.target.checked ? drawer.isDefault : false })} className="size-4 accent-blue-600" />Active</label>
          </div>
          <footer className="flex justify-end gap-2 border-t border-slate-200 p-4">
            <Button type="button" variant="outline" onClick={() => setDrawer(null)} disabled={saving}>Cancel</Button>
            <Button type="submit" disabled={saving}>{saving ? 'Saving…' : drawer.id ? 'Update' : 'Save'}</Button>
          </footer>
        </form>
      </section>
    </div>}
  </div>
}
