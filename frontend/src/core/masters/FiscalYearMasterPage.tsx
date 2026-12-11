import { useEffect, useState, type FormEvent } from 'react'
import { ArrowLeft, CalendarDays, FileText, Pencil, Plus, X } from 'lucide-react'
import { useNavigate } from 'react-router'
import { ApiError, api } from '@/shared/api/client'
import { Button } from '@/shared/ui'

type FiscalYear = {
  id: string
  name: string
  startDate: string
  endDate: string
  isActive: boolean
  isDefault: boolean
  isClosed: boolean
}

type FiscalYearForm = Omit<FiscalYear, 'id'> & { id?: string }

const inputClass = 'mt-1 h-9 w-full rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100'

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

const newFiscalYear = (hasDefault: boolean): FiscalYearForm => ({
  name: '',
  startDate: '',
  endDate: '',
  isActive: true,
  isDefault: !hasDefault,
  isClosed: false,
})

export default function FiscalYearMasterPage() {
  const navigate = useNavigate()
  const [years, setYears] = useState<FiscalYear[]>([])
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [form, setForm] = useState<FiscalYearForm | null>(null)

  const loadYears = async () => {
    setLoading(true)
    try {
      setYears(await api.get<FiscalYear[]>('/financial-years'))
      setError('')
    } catch (reason) {
      setError(errorMessage(reason))
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    void loadYears()
  }, [])

  const openNew = () => {
    setError('')
    setForm(newFiscalYear(years.some(year => year.isDefault)))
  }

  const openEdit = (year: FiscalYear) => {
    setError('')
    setForm({ ...year })
  }

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!form) return
    if (form.startDate > form.endDate) {
      setError('End date must be on or after the start date.')
      return
    }
    const existing = years.find(year => year.id === form.id)
    if (form.isClosed && !existing?.isClosed
      && !window.confirm(`Close "${form.name}"? New voucher numbers will no longer be allocated to this fiscal year.`))
      return

    setSaving(true)
    setError('')
    const { id, ...payload } = form
    try {
      if (id) await api.put(`/financial-years/${encodeURIComponent(id)}`, payload)
      else await api.post('/financial-years', payload)
      setForm(null)
      await loadYears()
    } catch (reason) {
      setError(errorMessage(reason))
    } finally {
      setSaving(false)
    }
  }

  const updateForm = (update: Partial<FiscalYearForm>) => {
    setForm(current => current ? { ...current, ...update } : current)
  }

  const back = () => {
    if (window.history.state?.idx) navigate(-1)
    else navigate('/')
  }

  return <div className="mx-auto max-w-[1500px] space-y-5">
    <header className="flex flex-wrap items-end justify-between gap-4">
      <div>
        <p className="text-xs text-slate-500">Master</p>
        <h1 className="mt-1 text-2xl font-bold tracking-tight text-slate-900">Fiscal Year</h1>
        <p className="mt-1 text-sm text-slate-500">Create or update a fiscal year for your company.</p>
      </div>
      <Button size="sm" variant="outline" onClick={back}><ArrowLeft size={15} /> Back</Button>
    </header>

    {error && <p role="alert" className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">{error}</p>}

    <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-4 py-3">
        <div>
          <h2 className="text-base font-semibold text-slate-900">Fiscal Years</h2>
          <p className="mt-0.5 text-xs text-slate-500">{years.length} fiscal years</p>
        </div>
        <Button size="sm" onClick={openNew}><Plus size={15} /> Add Fiscal Year</Button>
      </div>
      <div className="overflow-x-auto">
        <table className="w-full min-w-[850px] text-left text-sm">
          <thead className="bg-slate-50 text-[11px] font-semibold uppercase tracking-wide text-slate-600">
            <tr>{['#', 'Fiscal Year', 'Start Date', 'End Date', 'Default', 'Status', 'Actions'].map(column => <th key={column} className="px-4 py-3">{column}</th>)}</tr>
          </thead>
          <tbody className="divide-y divide-slate-200">
            {loading && <tr><td colSpan={7} className="px-4 py-10 text-center text-slate-500">Loading fiscal years...</td></tr>}
            {!loading && years.map((year, index) => {
              const status = year.isClosed ? 'Closed' : year.isActive ? 'Active' : 'Inactive'
              return <tr key={year.id} className="hover:bg-slate-50/70">
                <td className="px-4 py-3 text-slate-500">{index + 1}</td>
                <td className="px-4 py-3 font-medium text-slate-900">{year.name}</td>
                <td className="px-4 py-3 tabular-nums">{year.startDate}</td>
                <td className="px-4 py-3 tabular-nums">{year.endDate}</td>
                <td className="px-4 py-3">{year.isDefault ? <span className="rounded-full bg-indigo-50 px-2 py-1 text-xs font-medium text-indigo-700">Default</span> : '-'}</td>
                <td className="px-4 py-3"><span className={`rounded-full px-2 py-1 text-xs font-medium ${year.isActive ? 'bg-emerald-50 text-emerald-700' : year.isClosed ? 'bg-slate-100 text-slate-600' : 'bg-amber-50 text-amber-700'}`}>{status}</span></td>
                <td className="px-4 py-3">
                  <button type="button" aria-label={`Edit ${year.name}`} title={year.isClosed ? 'Closed fiscal years are read-only' : 'Edit fiscal year'} onClick={() => openEdit(year)} disabled={year.isClosed} className="grid size-7 place-items-center rounded-md bg-indigo-50 text-indigo-700 hover:bg-indigo-100 disabled:cursor-not-allowed disabled:opacity-40"><Pencil size={14} /></button>
                </td>
              </tr>
            })}
            {!loading && years.length === 0 && <tr><td colSpan={7} className="px-4 py-12 text-center text-sm text-slate-500"><FileText size={22} className="mx-auto mb-2 text-slate-400" />No fiscal years configured.</td></tr>}
          </tbody>
        </table>
      </div>
      <div className="border-t border-slate-200 px-4 py-2.5 text-xs text-slate-500">Showing {years.length} fiscal years</div>
    </section>

    {form && <div className="fixed inset-0 z-50 flex justify-end bg-slate-900/30" onMouseDown={event => { if (event.target === event.currentTarget && !saving) setForm(null) }}>
      <section role="dialog" aria-modal="true" aria-labelledby="fiscal-year-form-title" className="flex h-full w-full max-w-xl flex-col bg-white shadow-2xl">
        <header className="flex items-center justify-between border-b border-slate-200 px-5 py-4">
          <div><h2 id="fiscal-year-form-title" className="text-lg font-semibold text-slate-900">{form.id ? 'Edit Fiscal Year' : 'Fiscal Year Details'}</h2><p className="mt-0.5 text-xs text-slate-500">Fiscal year dates generate voucher series for company branches.</p></div>
          <button type="button" aria-label="Close form" onClick={() => setForm(null)} disabled={saving} className="grid size-8 place-items-center rounded-md text-slate-500 hover:bg-slate-100"><X size={18} /></button>
        </header>
        <form onSubmit={submit} className="flex min-h-0 flex-1 flex-col">
          <div className="flex-1 space-y-5 overflow-y-auto p-5">
            <section className="space-y-4 rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
              <h3 className="text-sm font-semibold text-slate-900">Fiscal Year Details</h3>
              <label className="block text-xs font-medium text-slate-600">Fiscal Year Name <span className="text-red-600">*</span>
                <input required maxLength={64} value={form.name} onChange={event => updateForm({ name: event.target.value })} disabled={form.isClosed} className={inputClass} />
              </label>
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <label className="block text-xs font-medium text-slate-600">Start Date <span className="text-red-600">*</span>
                  <input required type="date" value={form.startDate} onChange={event => updateForm({ startDate: event.target.value })} disabled={form.isClosed} className={inputClass} />
                </label>
                <label className="block text-xs font-medium text-slate-600">End Date <span className="text-red-600">*</span>
                  <input required type="date" min={form.startDate || undefined} value={form.endDate} onChange={event => updateForm({ endDate: event.target.value })} disabled={form.isClosed} className={inputClass} />
                </label>
              </div>
            </section>
            <section className="space-y-3 rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
              <h3 className="text-sm font-semibold text-slate-900">Options</h3>
              <label className="flex items-center gap-2 text-sm text-slate-700">
                <input type="checkbox" checked={form.isActive} disabled={form.isClosed} onChange={event => updateForm({ isActive: event.target.checked, isDefault: event.target.checked ? form.isDefault : false })} className="size-4 accent-indigo-600" />
                Active
              </label>
              <label className="flex items-center gap-2 text-sm text-slate-700">
                <input type="checkbox" checked={form.isDefault} disabled={form.isClosed} onChange={event => updateForm({ isDefault: event.target.checked, isActive: event.target.checked ? true : form.isActive })} className="size-4 accent-indigo-600" />
                Default Fiscal Year
              </label>
              <label className="flex items-center gap-2 text-sm text-slate-700">
                <input type="checkbox" checked={form.isClosed} disabled={!form.id || form.isClosed} onChange={event => updateForm({ isClosed: event.target.checked, isActive: event.target.checked ? false : form.isActive, isDefault: event.target.checked ? false : form.isDefault })} className="size-4 accent-indigo-600" />
                Fiscal Year Closed
              </label>
              {form.isClosed && <p role="status" className="rounded-lg bg-amber-50 p-3 text-xs text-amber-800">Closing prevents future voucher number allocation. This action requires fiscal-year close permission.</p>}
            </section>
            {!form.id && <p className="rounded-lg bg-indigo-50 p-3 text-xs text-indigo-800"><CalendarDays size={15} className="me-2 inline" />Voucher series will be generated from the previous fiscal year's configuration.</p>}
          </div>
          <footer className="flex justify-end gap-2 border-t border-slate-200 p-4">
            <Button type="button" variant="outline" onClick={() => setForm(null)} disabled={saving}>Cancel</Button>
            <Button type="submit" disabled={saving}>{saving ? 'Saving...' : 'Save'}</Button>
          </footer>
        </form>
      </section>
    </div>}
  </div>
}
