import { useEffect, useState, type FormEvent } from 'react'
import { ArrowLeft, Calculator, CircleAlert, FileText, History, Plus, Save, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router'
import { ApiError, api } from '@/shared/api/client'
import { Button } from '@/shared/ui'

type TaxType = 'Vat' | 'Gst' | 'SalesTax' | 'NoTax' | 'Other'
type RowType = 'OutputTax' | 'InputTax' | 'Adjustment' | 'ProfitTax' | 'Other'
type CalculationBase = 'NetAmount' | 'GrossAmount' | 'PreviousTax' | 'ItemQuantity' | 'FixedAmount'
type TaxCategory = { id: string; code: string; name: string; description: string | null; isActive: boolean }
type LedgerAccount = { id: string; code: string; name: string; type: string; isActive: boolean }
type TaxRow = {
  rowNumber: number
  componentName: string
  type: RowType
  ledgerAccountId: string
  percentage: number
  calculationBase: CalculationBase
}
type TaxVersion = {
  id: string
  rate: number
  effectiveFrom: string
  effectiveTo: string | null
  isInclusive: boolean
  calculationRows: TaxRow[]
}
type TaxMaster = {
  id: string
  code: string
  name: string
  countryCode: string
  type: TaxType
  isActive: boolean
  categoryIds: string[]
  rateVersion: TaxVersion | null
}
type TaxForm = {
  id?: string
  code: string
  name: string
  countryCode: string
  type: TaxType
  rate: number
  effectiveFrom: string
  effectiveTo: string
  isInclusive: boolean
  isActive: boolean
  categoryIds: string[]
  calculationRows: TaxRow[]
}
type CategoryForm = { code: string; name: string }

const inputClass = 'mt-1 h-10 w-full rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100'
const labelClass = 'block text-xs font-medium text-slate-700'
const newRow = (rate = 0): TaxRow => ({
  rowNumber: 1,
  componentName: 'Tax',
  type: 'Other',
  ledgerAccountId: '',
  percentage: rate,
  calculationBase: 'NetAmount',
})
const blankTax = (): TaxForm => ({
  code: '',
  name: '',
  countryCode: '',
  type: 'Vat',
  rate: 0,
  effectiveFrom: new Date().toISOString().slice(0, 10),
  effectiveTo: '',
  isInclusive: false,
  isActive: true,
  categoryIds: [],
  calculationRows: [newRow()],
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

export default function TaxMasterPage() {
  const navigate = useNavigate()
  const [taxes, setTaxes] = useState<TaxMaster[]>([])
  const [categories, setCategories] = useState<TaxCategory[]>([])
  const [accounts, setAccounts] = useState<LedgerAccount[]>([])
  const [form, setForm] = useState<TaxForm | null>(null)
  const [categoryForm, setCategoryForm] = useState<CategoryForm>({ code: '', name: '' })
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [history, setHistory] = useState<TaxVersion[] | null>(null)

  const load = async () => {
    try {
      const [taxRows, categoryRows, accountPage] = await Promise.all([
        api.get<TaxMaster[]>('/taxes?includeInactive=true'),
        api.get<TaxCategory[]>('/taxes/categories?includeInactive=true'),
        api.get<{ items: LedgerAccount[] }>('/accounts?page=1&pageSize=100&isActive=true'),
      ])
      setTaxes(taxRows)
      setCategories(categoryRows)
      setAccounts(accountPage.items)
      setError('')
    } catch (reason) {
      setError(errorMessage(reason))
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { void Promise.resolve().then(load) }, [])

  const edit = (tax: TaxMaster) => {
    const version = tax.rateVersion
    setSuccess('')
    setError('')
    setForm({
      id: tax.id,
      code: tax.code,
      name: tax.name,
      countryCode: tax.countryCode,
      type: tax.type,
      rate: version?.rate ?? 0,
      effectiveFrom: version?.effectiveFrom ?? new Date().toISOString().slice(0, 10),
      effectiveTo: version?.effectiveTo ?? '',
      isInclusive: version?.isInclusive ?? false,
      isActive: tax.isActive,
      categoryIds: tax.categoryIds.filter(id => categories.some(category => category.id === id && category.isActive)),
      calculationRows: version?.calculationRows.map(row => ({ ...row, ledgerAccountId: row.ledgerAccountId ?? '' })) ?? [newRow()],
    })
  }

  const updateForm = (update: Partial<TaxForm>) => setForm(current => current ? { ...current, ...update } : current)
  const updateRow = (index: number, update: Partial<TaxRow>) => {
    if (!form) return
    updateForm({ calculationRows: form.calculationRows.map((row, rowIndex) => rowIndex === index ? { ...row, ...update } : row) })
  }

  const save = async (saveAndNew: boolean) => {
    if (!form || saving) return
    if (form.categoryIds.length === 0) {
      setError('Select at least one active tax category.')
      return
    }
    if (form.effectiveTo && form.effectiveTo < form.effectiveFrom) {
      setError('Effective To must be on or after Effective From.')
      return
    }
    if (form.type === 'NoTax' && (form.rate !== 0 || form.calculationRows.some(row => row.percentage !== 0))) {
      setError('No Tax must have a zero rate and zero-rate calculation rows.')
      return
    }
    setSaving(true)
    setError('')
    setSuccess('')
    const payload = {
      code: form.code.trim(),
      name: form.name.trim(),
      countryCode: form.countryCode.trim().toUpperCase(),
      type: form.type,
      rate: Number(form.rate),
      effectiveFrom: form.effectiveFrom,
      effectiveTo: form.effectiveTo || null,
      isInclusive: form.isInclusive,
      isActive: form.isActive,
      categoryIds: form.categoryIds,
      calculationRows: form.calculationRows.map((row, index) => ({
        ...row,
        rowNumber: index + 1,
        componentName: row.componentName.trim(),
        ledgerAccountId: row.ledgerAccountId || null,
        percentage: Number(row.percentage),
      })),
    }
    try {
      if (form.id) await api.put(`/taxes/${encodeURIComponent(form.id)}`, payload)
      else await api.post('/taxes', payload)
      setSuccess(`Tax ${form.id ? 'updated' : 'created'} successfully.`)
      setForm(saveAndNew ? blankTax() : null)
      await load()
    } catch (reason) {
      setError(errorMessage(reason))
    } finally {
      setSaving(false)
    }
  }

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    void save(false)
  }

  const createCategory = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (saving || !categoryForm.code.trim() || !categoryForm.name.trim()) return
    setSaving(true)
    setError('')
    try {
      await api.post('/taxes/categories', categoryForm)
      setCategoryForm({ code: '', name: '' })
      await load()
    } catch (reason) {
      setError(errorMessage(reason))
    } finally {
      setSaving(false)
    }
  }

  const toggleCategory = async (category: TaxCategory) => {
    setError('')
    try {
      await api.put(`/taxes/categories/${encodeURIComponent(category.id)}`, {
        name: category.name,
        description: category.description,
        isActive: !category.isActive,
      })
      await load()
    } catch (reason) {
      setError(errorMessage(reason))
    }
  }

  const showHistory = async (tax: TaxMaster) => {
    try {
      setHistory(await api.get<TaxVersion[]>(`/taxes/${encodeURIComponent(tax.id)}/versions`))
      setError('')
    } catch (reason) {
      setError(errorMessage(reason))
    }
  }

  return <div className="mx-auto max-w-[1500px] space-y-5">
    <header className="flex flex-wrap items-end justify-between gap-4">
      <div>
        <p className="text-xs text-slate-500">Master</p>
        <h1 className="mt-1 flex items-center gap-2 text-2xl font-bold tracking-tight text-slate-900"><Calculator size={23} className="text-indigo-600" />Tax Master</h1>
        <p className="mt-1 text-sm text-slate-500">Configure company tax rates, effective dates, categories and calculation components.</p>
      </div>
      <Button size="sm" variant="outline" onClick={() => navigate(-1)}><ArrowLeft size={15} /> Back</Button>
    </header>

    {error && <p role="alert" className="flex items-start gap-2 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700"><CircleAlert size={17} className="mt-0.5 shrink-0" />{error}</p>}
    {success && <p role="status" className="rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-700">{success}</p>}

    <div className="grid items-start gap-5 xl:grid-cols-[minmax(0,1fr)_340px]">
      <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-4 py-3">
          <div>
            <h2 className="text-base font-semibold text-slate-900">Tax Rates</h2>
            <p className="mt-0.5 text-xs text-slate-500">{taxes.length} tax configurations</p>
          </div>
          <Button size="sm" onClick={() => { setError(''); setForm(blankTax()) }}><Plus size={15} /> Add Tax</Button>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full min-w-[780px] text-left text-sm">
            <thead className="bg-slate-50 text-[11px] font-semibold uppercase tracking-wide text-slate-600">
              <tr>{['Code', 'Tax Name', 'Country', 'Type', 'Rate', 'Effective From', 'Status', 'Actions'].map(label => <th key={label} className="px-4 py-3">{label}</th>)}</tr>
            </thead>
            <tbody className="divide-y divide-slate-200">
              {loading && <tr><td colSpan={8} className="px-4 py-10 text-center text-slate-500">Loading tax masters...</td></tr>}
              {!loading && taxes.map(tax => <tr key={tax.id} className="hover:bg-slate-50/70">
                <td className="px-4 py-3 font-medium text-slate-900">{tax.code}</td>
                <td className="px-4 py-3">{tax.name}</td>
                <td className="px-4 py-3">{tax.countryCode}</td>
                <td className="px-4 py-3">{tax.type === 'Vat' ? 'VAT' : tax.type === 'Gst' ? 'GST' : tax.type === 'SalesTax' ? 'Sales Tax' : tax.type === 'NoTax' ? 'No Tax' : 'Other'}</td>
                <td className="px-4 py-3 tabular-nums">{tax.rateVersion ? `${tax.rateVersion.rate}%` : 'No rate'}</td>
                <td className="px-4 py-3 tabular-nums">{tax.rateVersion?.effectiveFrom ?? '-'}</td>
                <td className="px-4 py-3"><span className={`rounded-full px-2 py-1 text-xs font-medium ${tax.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-600'}`}>{tax.isActive ? 'Active' : 'Inactive'}</span></td>
                <td className="px-4 py-3">
                  <div className="flex gap-2">
                    <button type="button" onClick={() => edit(tax)} className="text-xs font-medium text-indigo-700 hover:underline">Edit</button>
                    <button type="button" onClick={() => void showHistory(tax)} className="text-xs font-medium text-slate-600 hover:underline" aria-label={`View ${tax.name} rate history`}><History size={15} /></button>
                  </div>
                </td>
              </tr>)}
              {!loading && taxes.length === 0 && <tr><td colSpan={8} className="px-4 py-12 text-center text-sm text-slate-500"><FileText size={22} className="mx-auto mb-2 text-slate-400" />No tax masters configured yet.</td></tr>}
            </tbody>
          </table>
        </div>
      </section>

      <aside className="space-y-5">
        <section className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
          <h2 className="text-sm font-semibold text-slate-900">Tax Categories</h2>
          <p className="mt-1 text-xs leading-5 text-slate-500">Company-scoped labels for classifying tax treatments.</p>
          <div className="mt-3 divide-y divide-slate-100">
            {categories.map(category => <div key={category.id} className="flex items-center justify-between gap-2 py-2">
              <div><p className="text-sm font-medium text-slate-800">{category.name}</p><p className="text-[11px] text-slate-500">{category.code}</p></div>
              <button type="button" onClick={() => void toggleCategory(category)} className={`rounded-full px-2 py-1 text-[10px] font-medium ${category.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-500'}`}>{category.isActive ? 'Active' : 'Inactive'}</button>
            </div>)}
            {categories.length === 0 && !loading && <p className="py-3 text-xs text-slate-500">No categories loaded.</p>}
          </div>
          <form onSubmit={event => void createCategory(event)} className="mt-3 space-y-2 border-t border-slate-100 pt-3">
            <label className={labelClass}>Add category
              <div className="mt-1 grid grid-cols-[90px_1fr] gap-2">
                <input className="h-9 min-w-0 rounded-lg border border-slate-300 px-2 text-sm" value={categoryForm.code} onChange={event => setCategoryForm(current => ({ ...current, code: event.target.value }))} placeholder="Code" maxLength={32} required />
                <input className="h-9 min-w-0 rounded-lg border border-slate-300 px-2 text-sm" value={categoryForm.name} onChange={event => setCategoryForm(current => ({ ...current, name: event.target.value }))} placeholder="Category name" maxLength={128} required />
              </div>
            </label>
            <Button size="sm" variant="outline" disabled={saving}><Plus size={14} /> Add Category</Button>
          </form>
        </section>
        <section className="rounded-xl border border-indigo-100 bg-indigo-50/70 p-4 text-xs leading-5 text-indigo-900">
          <h2 className="font-semibold">Setup note</h2>
          <p className="mt-1">Country is entered as a two-letter ISO code. Input and output tax components must map to an active ledger account with the matching asset or liability classification.</p>
          <p className="mt-2">Rate versions are effective-dated. Historical document snapshots and posting integration are not available in the current preview-only invoice screens.</p>
        </section>
      </aside>
    </div>

    {form && <div className="fixed inset-0 z-50 overflow-y-auto bg-slate-950/40 p-3 sm:p-6" role="presentation">
      <section role="dialog" aria-modal="true" aria-labelledby="tax-form-title" className="mx-auto my-6 max-w-4xl overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-xl">
        <div className="flex items-start justify-between border-b border-slate-200 px-5 py-4">
          <div><h2 id="tax-form-title" className="text-lg font-semibold text-slate-900">{form.id ? 'Edit Tax Master' : 'Create Tax Master'}</h2><p className="mt-1 text-xs text-slate-500">Enter tax details and the first or next effective rate version.</p></div>
          <button type="button" onClick={() => setForm(null)} className="rounded-md px-2 py-1 text-slate-500 hover:bg-slate-100" aria-label="Close tax form">×</button>
        </div>
        <form onSubmit={submit}>
          <div className="grid gap-4 p-5 md:grid-cols-2">
            <label className={labelClass}>Tax Code *
              <input className={inputClass} value={form.code} onChange={event => updateForm({ code: event.target.value })} maxLength={32} required />
            </label>
            <label className={labelClass}>Tax Name *
              <input className={inputClass} value={form.name} onChange={event => updateForm({ name: event.target.value })} maxLength={128} required />
            </label>
            <label className={labelClass}>Country Code (ISO 3166-1 alpha-2) *
              <input className={inputClass} value={form.countryCode} onChange={event => updateForm({ countryCode: event.target.value.toUpperCase() })} maxLength={2} minLength={2} placeholder="e.g. GB" required />
            </label>
            <label className={labelClass}>Tax Type *
              <select className={inputClass} value={form.type} onChange={event => {
                const type = event.target.value as TaxType
                updateForm({ type, ...(type === 'NoTax' ? { rate: 0, calculationRows: form.calculationRows.map(row => ({ ...row, percentage: 0 })) } : {}) })
              }}>
                <option value="Vat">VAT</option><option value="Gst">GST</option><option value="SalesTax">Sales Tax</option><option value="NoTax">No Tax</option><option value="Other">Other</option>
              </select>
            </label>
            <label className={labelClass}>Default Rate (%) *
              <input className={inputClass} type="number" min="0" max="100" step="0.0001" value={form.rate} disabled={form.type === 'NoTax'} onChange={event => {
                const rate = Number(event.target.value)
                updateForm({ rate, calculationRows: form.calculationRows.length === 1 && form.calculationRows[0].componentName === 'Tax'
                  ? [{ ...form.calculationRows[0], percentage: rate }]
                  : form.calculationRows })
              }} required />
            </label>
            <label className={labelClass}>Effective From *
              <input className={inputClass} type="date" value={form.effectiveFrom} onChange={event => updateForm({ effectiveFrom: event.target.value })} required />
            </label>
            <label className={labelClass}>Effective To
              <input className={inputClass} type="date" value={form.effectiveTo} min={form.effectiveFrom} onChange={event => updateForm({ effectiveTo: event.target.value })} />
            </label>
            <label className="flex items-center gap-2 pt-5 text-sm text-slate-700"><input type="checkbox" checked={form.isInclusive} onChange={event => updateForm({ isInclusive: event.target.checked })} /> Tax-inclusive pricing</label>
            <label className="flex items-center gap-2 pt-5 text-sm text-slate-700"><input type="checkbox" checked={form.isActive} onChange={event => updateForm({ isActive: event.target.checked })} /> Active</label>

            <fieldset className="md:col-span-2">
              <legend className="text-xs font-semibold text-slate-700">Applicable Categories *</legend>
              <div className="mt-2 flex flex-wrap gap-2">
                {categories.filter(category => category.isActive).map(category => <label key={category.id} className="flex items-center gap-2 rounded-lg border border-slate-200 px-3 py-2 text-xs text-slate-700">
                  <input type="checkbox" checked={form.categoryIds.includes(category.id)} onChange={event => updateForm({ categoryIds: event.target.checked ? [...form.categoryIds, category.id] : form.categoryIds.filter(id => id !== category.id) })} />
                  {category.name}
                </label>)}
              </div>
            </fieldset>

            <div className="md:col-span-2">
              <div className="flex items-center justify-between"><div><h3 className="text-sm font-semibold text-slate-800">Calculation Components</h3><p className="mt-1 text-xs text-slate-500">Rows calculate in sequence; Previous Tax uses the prior row's amount.</p></div>
                <Button type="button" size="sm" variant="outline" onClick={() => updateForm({ calculationRows: [...form.calculationRows, { ...newRow(), rowNumber: form.calculationRows.length + 1 }] })}><Plus size={14} /> Add Row</Button>
              </div>
              <div className="mt-3 space-y-3">
                {form.calculationRows.map((row, index) => <div key={index} className="grid gap-2 rounded-xl border border-slate-200 bg-slate-50/70 p-3 sm:grid-cols-2 lg:grid-cols-[1.2fr_1fr_1fr_1fr_1fr_auto]">
                  <label className={labelClass}>Component<input className={inputClass} value={row.componentName} onChange={event => updateRow(index, { componentName: event.target.value })} maxLength={64} required /></label>
                  <label className={labelClass}>Type<select className={inputClass} value={row.type} onChange={event => updateRow(index, { type: event.target.value as RowType })}>
                    <option value="Other">Other</option><option value="OutputTax">Output Tax</option><option value="InputTax">Input Tax</option><option value="Adjustment">Adjustment</option><option value="ProfitTax">Profit Tax</option>
                  </select></label>
                  <label className={labelClass}>Ledger Account{row.type === 'InputTax' || row.type === 'OutputTax' ? ' *' : ''}
                    <select className={inputClass} value={row.ledgerAccountId} onChange={event => updateRow(index, { ledgerAccountId: event.target.value })} required={row.type === 'InputTax' || row.type === 'OutputTax'}>
                      <option value="">Select ledger account</option>
                      {accounts.filter(account => row.type === 'InputTax' ? account.type === 'Asset' : row.type === 'OutputTax' ? account.type === 'Liability' : true).map(account => <option key={account.id} value={account.id}>{account.code} — {account.name}</option>)}
                    </select>
                  </label>
                  <label className={labelClass}>Percentage<input className={inputClass} type="number" min="-99.9999" max="100" step="0.0001" value={row.percentage} onChange={event => updateRow(index, { percentage: Number(event.target.value) })} disabled={form.type === 'NoTax'} required /></label>
                  <label className={labelClass}>Calculation Base<select className={inputClass} value={row.calculationBase} onChange={event => updateRow(index, { calculationBase: event.target.value as CalculationBase })}>
                    <option value="NetAmount">Net Amount</option><option value="GrossAmount">Gross Amount</option><option value="PreviousTax">Previous Tax</option><option value="ItemQuantity">Item Quantity</option><option value="FixedAmount">Fixed Amount</option>
                  </select></label>
                  <button type="button" aria-label={`Remove component row ${index + 1}`} onClick={() => updateForm({ calculationRows: form.calculationRows.filter((_, rowIndex) => rowIndex !== index) })} disabled={form.calculationRows.length <= 1} className="mt-5 grid size-9 place-items-center rounded-lg text-slate-500 hover:bg-red-50 hover:text-red-600 disabled:opacity-30"><Trash2 size={16} /></button>
                </div>)}
              </div>
            </div>
          </div>
          <div className="flex flex-wrap justify-end gap-2 border-t border-slate-200 bg-slate-50 px-5 py-4">
            <Button type="button" size="sm" variant="outline" onClick={() => setForm(null)}>Cancel</Button>
            <Button type="button" size="sm" variant="outline" disabled={saving} onClick={event => {
              const parentForm = event.currentTarget.form
              if (parentForm?.reportValidity()) void save(true)
            }}><Plus size={14} /> Save &amp; New</Button>
            <Button type="submit" size="sm" disabled={saving}><Save size={14} /> {saving ? 'Saving...' : 'Save Tax'}</Button>
          </div>
        </form>
      </section>
    </div>}

    {history && <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/40 p-3" role="presentation">
      <section role="dialog" aria-modal="true" aria-labelledby="tax-history-title" className="w-full max-w-xl rounded-2xl bg-white shadow-xl">
        <div className="flex items-center justify-between border-b border-slate-200 px-5 py-4"><h2 id="tax-history-title" className="font-semibold text-slate-900">Rate History</h2><button type="button" onClick={() => setHistory(null)} className="px-2 text-slate-500" aria-label="Close rate history">×</button></div>
        <div className="max-h-[60vh] overflow-y-auto p-5">
          {history.map(version => <div key={version.id} className="flex justify-between gap-3 border-b border-slate-100 py-3 text-sm"><div><p className="font-medium text-slate-800">{version.rate}%{version.isInclusive ? ' · Inclusive' : ' · Exclusive'}</p><p className="text-xs text-slate-500">{version.effectiveFrom} – {version.effectiveTo ?? 'Open ended'}</p></div><span className="text-xs text-slate-500">{version.calculationRows.length} component{version.calculationRows.length === 1 ? '' : 's'}</span></div>)}
          {history.length === 0 && <p className="text-sm text-slate-500">No versions found.</p>}
        </div>
      </section>
    </div>}
  </div>
}
