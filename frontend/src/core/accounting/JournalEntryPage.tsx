import { useEffect, useMemo, useState, type FormEvent } from 'react'
import { CircleAlert, FileText, Plus, Save, Trash2, X } from 'lucide-react'
import { ApiError, api } from '@/shared/api/client'
import { Button } from '@/shared/ui'

type Branch = { id: string; name: string; code: string | null; isHeadOffice: boolean }
type FinancialYear = { id: string; name: string; startDate: string; endDate: string; isActive: boolean; isDefault: boolean; isClosed: boolean }
type LedgerAccount = { id: string; code: string; name: string; isActive: boolean; accountGroupName: string }
type JournalLine = { lineNumber: number; ledgerAccountId: string; accountCode: string; accountName: string; description: string | null; debit: number; credit: number }
type Journal = {
  id: string
  number: string
  entryDate: string
  branchId: string
  financialYearId: string
  description: string
  status: 'Draft' | 'Posted'
  totalDebit: number
  totalCredit: number
  lines: JournalLine[]
}
type JournalPage = { items: Journal[]; page: number; pageSize: number; totalCount: number; totalPages: number }
type JournalForm = { id?: string; entryDate: string; branchId: string; financialYearId: string; description: string; lines: { ledgerAccountId: string; description: string; debit: string; credit: string }[] }

const inputClass = 'mt-1 h-9 w-full rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100'
const today = () => new Date().toISOString().slice(0, 10)
const blankLine = () => ({ ledgerAccountId: '', description: '', debit: '', credit: '' })
const emptyForm = (branchId = '', financialYearId = ''): JournalForm => ({
  entryDate: today(), branchId, financialYearId, description: '', lines: [blankLine(), blankLine()],
})
const errorMessage = (error: unknown) => {
  if (error instanceof ApiError) {
    if (error.body && typeof error.body === 'object') {
      const body = error.body as { detail?: unknown; title?: unknown; errors?: Record<string, string[]> }
      if (typeof body.detail === 'string') return body.detail
      if (typeof body.title === 'string') return body.title
      if (body.errors) return Object.values(body.errors).flat().join(' ')
    }
    return `The request failed (${error.status}).`
  }
  return error instanceof Error ? error.message : 'An unexpected error occurred.'
}

export default function JournalEntryPage() {
  const [branches, setBranches] = useState<Branch[]>([])
  const [years, setYears] = useState<FinancialYear[]>([])
  const [accounts, setAccounts] = useState<LedgerAccount[]>([])
  const [journals, setJournals] = useState<JournalPage>({ items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 0 })
  const [selectedStatus, setSelectedStatus] = useState<'All' | 'Draft' | 'Posted'>('All')
  const [page, setPage] = useState(1)
  const [loadedRequestKey, setLoadedRequestKey] = useState('')
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [refresh, setRefresh] = useState(0)
  const [form, setForm] = useState<JournalForm | null>(null)
  const requestKey = useMemo(() => {
    const params = new URLSearchParams({ page: String(page), pageSize: '10' })
    if (selectedStatus !== 'All') params.set('status', selectedStatus)
    return params.toString()
  }, [selectedStatus, page])
  const loading = loadedRequestKey !== requestKey

  useEffect(() => {
    let active = true
    Promise.all([
      api.get<Branch[]>('/branches'),
      api.get<FinancialYear[]>('/financial-years'),
      api.get<{ items: LedgerAccount[] }>('/accounts?page=1&pageSize=100&isActive=true'),
    ]).then(([branchRows, yearRows, accountPage]) => {
      if (!active) return
      setBranches(branchRows)
      setYears(yearRows)
      setAccounts(accountPage.items)
      const branchId = branchRows.find(branch => branch.isHeadOffice)?.id ?? branchRows[0]?.id ?? ''
      const yearId = yearRows.find(year => year.isDefault && year.isActive && !year.isClosed)?.id
        ?? yearRows.find(year => year.isActive && !year.isClosed)?.id ?? ''
      setForm(current => current ?? emptyForm(branchId, yearId))
    }).catch(reason => { if (active) setError(errorMessage(reason)) })
    return () => { active = false }
  }, [])

  useEffect(() => {
    let active = true
    api.get<JournalPage>(`/journals?${requestKey}`)
      .then(result => { if (active) { setJournals(result); setError('') } })
      .catch(reason => { if (active) setError(errorMessage(reason)) })
      .finally(() => { if (active) setLoadedRequestKey(requestKey) })
    return () => { active = false }
  }, [requestKey, refresh])

  const debit = useMemo(() => form?.lines.reduce((sum, line) => sum + (Number(line.debit) || 0), 0) ?? 0, [form])
  const credit = useMemo(() => form?.lines.reduce((sum, line) => sum + (Number(line.credit) || 0), 0) ?? 0, [form])
  const balanced = Math.round(debit * 10000) === Math.round(credit * 10000)

  const updateForm = (update: Partial<JournalForm>) => setForm(current => current ? { ...current, ...update } : current)
  const updateLine = (index: number, patch: Partial<JournalForm['lines'][number]>) => {
    if (!form) return
    updateForm({ lines: form.lines.map((line, lineIndex) => lineIndex === index ? { ...line, ...patch } : line) })
  }
  const edit = (journal: Journal) => setForm({
    id: journal.id,
    entryDate: journal.entryDate,
    branchId: journal.branchId,
    financialYearId: journal.financialYearId,
    description: journal.description,
    lines: journal.lines.map(line => ({
      ledgerAccountId: line.ledgerAccountId,
      description: line.description ?? '',
      debit: line.debit ? String(line.debit) : '',
      credit: line.credit ? String(line.credit) : '',
    })),
  })

  const save = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!form || saving) return
    setSaving(true)
    setError('')
    setNotice('')
    const payload = {
      entryDate: form.entryDate,
      branchId: form.branchId,
      financialYearId: form.financialYearId,
      description: form.description.trim(),
      sourceModule: null,
      sourceReference: null,
      lines: form.lines.map(line => ({
        ledgerAccountId: line.ledgerAccountId,
        description: line.description.trim() || null,
        debit: Number(line.debit) || 0,
        credit: Number(line.credit) || 0,
      })),
    }
    try {
      if (form.id) await api.put(`/journals/${encodeURIComponent(form.id)}`, payload)
      else await api.post('/journals', payload)
      setNotice(`Journal ${form.id ? 'updated' : 'saved as draft'}.`)
      setForm(null)
      setRefresh(value => value + 1)
    } catch (reason) { setError(errorMessage(reason)) }
    finally { setSaving(false) }
  }

  const post = async (journal: Journal) => {
    if (!window.confirm(`Post journal ${journal.number}? Posted journals cannot be edited.`)) return
    setError('')
    setNotice('')
    try {
      await api.post(`/journals/${encodeURIComponent(journal.id)}/post`)
      setNotice(`Journal ${journal.number} was posted.`)
      setRefresh(value => value + 1)
    } catch (reason) { setError(errorMessage(reason)) }
  }

  const activeYears = years.filter(year => year.isActive && !year.isClosed)

  return <div className="mx-auto max-w-[1500px] space-y-5">
    <header className="flex flex-wrap items-end justify-between gap-4">
      <div><p className="text-xs text-slate-500">Transaction / Accounting</p><h1 className="mt-1 text-2xl font-bold tracking-tight text-slate-900">Journal Entries</h1><p className="mt-1 text-sm text-slate-500">Create balanced entries and review posted accounting activity.</p></div>
      <Button size="sm" onClick={() => { setError(''); setForm(emptyForm(branches.find(branch => branch.isHeadOffice)?.id ?? branches[0]?.id ?? '', activeYears.find(year => year.isDefault)?.id ?? activeYears[0]?.id ?? '')) }} disabled={!branches.length || !activeYears.length}><Plus size={15} />New Journal</Button>
    </header>
    {error && <p role="alert" className="flex items-start gap-2 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700"><CircleAlert size={17} className="mt-0.5 shrink-0" />{error}</p>}
    {notice && <p role="status" className="rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-700">{notice}</p>}

    <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-4 py-3">
        <div><h2 className="font-semibold text-slate-900">All Journals</h2><p className="mt-0.5 text-xs text-slate-500">{journals.totalCount} entries</p></div>
        <select aria-label="Filter journals by status" value={selectedStatus} onChange={event => { setSelectedStatus(event.target.value as typeof selectedStatus); setPage(1) }} className="h-9 rounded-lg border border-slate-300 bg-white px-3 text-xs">
          <option value="All">All statuses</option><option value="Draft">Draft</option><option value="Posted">Posted</option>
        </select>
      </div>
      <div className="overflow-x-auto">
        <table className="w-full min-w-[850px] text-left text-sm">
          <thead className="bg-slate-50 text-[11px] font-semibold uppercase tracking-wide text-slate-600"><tr>
            {['Journal #', 'Date', 'Description', 'Debit', 'Credit', 'Status', 'Actions'].map(item => <th key={item} className={`px-4 py-3 ${['Debit', 'Credit', 'Actions'].includes(item) ? 'text-right' : ''}`}>{item}</th>)}
          </tr></thead>
          <tbody className="divide-y divide-slate-100">
            {loading && <tr><td colSpan={7} className="px-4 py-12 text-center text-slate-500">Loading journal entries...</td></tr>}
            {!loading && journals.items.map(journal => <tr key={journal.id} className="hover:bg-slate-50/70">
              <td className="px-4 py-3 font-mono text-xs font-semibold">{journal.number}</td><td className="px-4 py-3 text-slate-600">{journal.entryDate}</td><td className="px-4 py-3">{journal.description}</td><td className="px-4 py-3 text-right tabular-nums">{journal.totalDebit.toFixed(3)}</td><td className="px-4 py-3 text-right tabular-nums">{journal.totalCredit.toFixed(3)}</td>
              <td className="px-4 py-3"><span className={`rounded-full px-2 py-1 text-[10px] font-medium ${journal.status === 'Posted' ? 'bg-emerald-50 text-emerald-700' : 'bg-amber-50 text-amber-700'}`}>{journal.status}</span></td>
              <td className="px-4 py-3 text-right"><div className="inline-flex gap-3">
                {journal.status === 'Draft' && <><button type="button" onClick={() => edit(journal)} className="text-xs font-medium text-blue-700 hover:underline">Edit</button><button type="button" onClick={() => void post(journal)} className="text-xs font-medium text-emerald-700 hover:underline">Post</button></>}
              </div></td>
            </tr>)}
            {!loading && journals.items.length === 0 && <tr><td colSpan={7} className="px-4 py-12 text-center text-sm text-slate-500"><FileText size={22} className="mx-auto mb-2 text-slate-400" />No journal entries to display.</td></tr>}
          </tbody>
        </table>
      </div>
      <footer className="flex items-center justify-between border-t border-slate-200 px-4 py-3 text-xs text-slate-500">
        <span>Showing {journals.totalCount ? (page - 1) * 10 + 1 : 0}–{Math.min(page * 10, journals.totalCount)} of {journals.totalCount}</span>
        <div className="flex items-center gap-2"><button type="button" disabled={page <= 1 || loading} onClick={() => setPage(current => current - 1)} className="rounded border border-slate-300 px-2 py-1 disabled:opacity-40">Previous</button><span>Page {journals.totalPages ? page : 0} of {journals.totalPages}</span><button type="button" disabled={page >= journals.totalPages || loading} onClick={() => setPage(current => current + 1)} className="rounded border border-slate-300 px-2 py-1 disabled:opacity-40">Next</button></div>
      </footer>
    </section>

    {form && <div className="fixed inset-0 z-50 overflow-y-auto bg-slate-950/40 p-3 sm:p-6">
      <section role="dialog" aria-modal="true" aria-labelledby="journal-form-title" className="mx-auto my-6 max-w-5xl overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-xl">
        <header className="flex items-start justify-between border-b border-slate-200 px-5 py-4">
          <div><h2 id="journal-form-title" className="font-semibold text-slate-900">{form.id ? 'Edit Journal Draft' : 'New Journal Draft'}</h2><p className="mt-1 text-xs text-slate-500">Drafts can be saved before balancing; posting requires equal debits and credits.</p></div>
          <button type="button" onClick={() => setForm(null)} className="rounded p-1 text-slate-500 hover:bg-slate-100" aria-label="Close journal form"><X size={18} /></button>
        </header>
        <form onSubmit={event => void save(event)}>
          <div className="grid gap-3 p-5 md:grid-cols-2 lg:grid-cols-4">
            <label className="text-xs font-medium text-slate-700">Journal Date *
              <input className={inputClass} type="date" value={form.entryDate} min={activeYears.find(year => year.id === form.financialYearId)?.startDate} max={activeYears.find(year => year.id === form.financialYearId)?.endDate} onChange={event => updateForm({ entryDate: event.target.value })} required />
            </label>
            <label className="text-xs font-medium text-slate-700">Branch *
              <select className={inputClass} value={form.branchId} onChange={event => updateForm({ branchId: event.target.value })} required>{branches.map(branch => <option key={branch.id} value={branch.id}>{branch.code ? `${branch.code} — ` : ''}{branch.name}</option>)}</select>
            </label>
            <label className="text-xs font-medium text-slate-700">Financial Year *
              <select className={inputClass} value={form.financialYearId} onChange={event => {
                const year = activeYears.find(item => item.id === event.target.value)
                updateForm({ financialYearId: event.target.value, ...(year ? { entryDate: year.startDate } : {}) })
              }} required>{activeYears.map(year => <option key={year.id} value={year.id}>{year.name} · {year.startDate} – {year.endDate}</option>)}</select>
            </label>
            <label className="text-xs font-medium text-slate-700">Description *
              <input className={inputClass} value={form.description} onChange={event => updateForm({ description: event.target.value })} maxLength={512} required />
            </label>
          </div>
          <div className="overflow-x-auto px-5">
            <table className="w-full min-w-[760px] text-left text-sm">
              <thead className="bg-slate-50 text-[11px] font-semibold uppercase text-slate-600"><tr><th className="px-3 py-2">Account *</th><th className="px-3 py-2">Line Description</th><th className="px-3 py-2 text-right">Debit</th><th className="px-3 py-2 text-right">Credit</th><th className="w-10" /></tr></thead>
              <tbody className="divide-y divide-slate-100">
                {form.lines.map((line, index) => <tr key={index}>
                  <td className="px-2 py-2"><select className={inputClass} value={line.ledgerAccountId} onChange={event => updateLine(index, { ledgerAccountId: event.target.value })} required><option value="">Select ledger</option>{accounts.map(account => <option key={account.id} value={account.id}>{account.code} — {account.name}</option>)}</select></td>
                  <td className="px-2 py-2"><input className={inputClass} value={line.description} onChange={event => updateLine(index, { description: event.target.value })} maxLength={256} placeholder="Optional" /></td>
                  <td className="px-2 py-2"><input className={`${inputClass} text-right tabular-nums`} type="number" min="0" step="0.0001" value={line.debit} onChange={event => updateLine(index, { debit: event.target.value, ...(event.target.value ? { credit: '' } : {}) })} placeholder="0.000" /></td>
                  <td className="px-2 py-2"><input className={`${inputClass} text-right tabular-nums`} type="number" min="0" step="0.0001" value={line.credit} onChange={event => updateLine(index, { credit: event.target.value, ...(event.target.value ? { debit: '' } : {}) })} placeholder="0.000" /></td>
                  <td className="px-2 py-2"><button type="button" aria-label={`Remove journal line ${index + 1}`} disabled={form.lines.length <= 2} onClick={() => updateForm({ lines: form.lines.filter((_, lineIndex) => lineIndex !== index) })} className="rounded p-2 text-slate-400 hover:bg-red-50 hover:text-red-600 disabled:opacity-30"><Trash2 size={15} /></button></td>
                </tr>)}
              </tbody>
            </table>
          </div>
          <div className="flex flex-wrap items-center justify-between gap-3 px-5 py-4">
            <Button type="button" size="sm" variant="outline" onClick={() => updateForm({ lines: [...form.lines, blankLine()] })}><Plus size={14} />Add Line</Button>
            <div className={`text-sm font-semibold tabular-nums ${balanced ? 'text-emerald-700' : 'text-rose-700'}`}>Debit {debit.toFixed(4)} · Credit {credit.toFixed(4)} · {balanced ? 'Balanced' : 'Unbalanced'}</div>
          </div>
          <footer className="flex justify-end gap-2 border-t border-slate-200 bg-slate-50 px-5 py-4">
            <Button type="button" size="sm" variant="outline" onClick={() => setForm(null)}>Cancel</Button>
            <Button type="submit" size="sm" disabled={saving}><Save size={14} />{saving ? 'Saving...' : form.id ? 'Update Draft' : 'Save Draft'}</Button>
          </footer>
        </form>
      </section>
    </div>}
  </div>
}
