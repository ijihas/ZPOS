import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router'
import { Download, FileText, Pencil, Plus, Printer, Search, Trash2 } from 'lucide-react'
import { Button } from '@/shared/ui'
import { getInvoiceList, removeInvoice, type InvoiceStatus, type InvoiceSummary } from './invoiceStore'

const statusStyle: Record<InvoiceStatus, string> = {
  Draft: 'bg-slate-100 text-slate-700',
  Posted: 'bg-emerald-50 text-emerald-700',
}

const money = (value: number) => `BHD ${value.toFixed(3)}`
const dateLabel = (value: string) => new Date(`${value}T00:00:00`).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' })

export default function SalesInvoiceListPage() {
  const navigate = useNavigate()
  const [invoices, setInvoices] = useState(getInvoiceList)
  const [query, setQuery] = useState('')
  const [status, setStatus] = useState<'All' | InvoiceStatus>('All')

  const filtered = useMemo(() => invoices.filter((invoice) =>
    (status === 'All' || invoice.status === status) &&
    `${invoice.number} ${invoice.customer} ${invoice.employee}`.toLowerCase().includes(query.toLowerCase()),
  ), [invoices, query, status])

  const deleteInvoice = (invoice: InvoiceSummary) => {
    if (!window.confirm(`Delete invoice ${invoice.number}?`)) return
    setInvoices(removeInvoice(invoice.id))
  }

  const exportInvoice = (invoice: InvoiceSummary) => {
    const rows = [
      ['Invoice #', 'Customer', 'Date', 'Employee', 'Grand Total (BHD)', 'Status'],
      [invoice.number, invoice.customer, invoice.date, invoice.employee, invoice.total.toFixed(3), invoice.status],
    ]
    const csv = rows.map((row) => row.map((value) => `"${value.replaceAll('"', '""')}"`).join(',')).join('\r\n')
    const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }))
    const link = document.createElement('a')
    link.href = url
    link.download = `${invoice.number}.csv`
    link.click()
    window.setTimeout(() => URL.revokeObjectURL(url), 1000)
  }

  return (
    <div className="mx-auto max-w-[1500px] space-y-5">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <p className="text-xs text-slate-500">Transaction / Sales</p>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-slate-900">Sales Invoices</h1>
          <p className="mt-1 text-sm text-slate-500">View, edit, print, and manage customer invoices.</p>
        </div>
        <Button size="sm" onClick={() => navigate('/sales/invoices/new')}><Plus size={15} /> Add New Invoice</Button>
      </header>

      <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-4 py-3">
          <div><h2 className="text-base font-semibold text-slate-900">All Invoices</h2><p className="mt-0.5 text-xs text-slate-500">{filtered.length} invoices</p></div>
          <div className="flex flex-wrap items-center gap-2">
            <label className="relative">
              <Search size={15} className="absolute start-3 top-1/2 -translate-y-1/2 text-slate-400" />
              <input value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Search invoice or customer" className="h-8 w-56 rounded-lg border border-slate-300 ps-9 pe-3 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100" />
            </label>
            <select aria-label="Filter invoices by status" value={status} onChange={(event) => setStatus(event.target.value as 'All' | InvoiceStatus)} className="h-8 rounded-lg border border-slate-300 bg-white px-2 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100">
              <option value="All">All statuses</option><option value="Draft">Draft</option><option value="Posted">Posted</option>
            </select>
          </div>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full min-w-[800px] text-left text-sm">
            <thead className="bg-slate-100 text-[11px] font-semibold uppercase tracking-wide text-slate-600"><tr><th className="px-4 py-2.5">Invoice #</th><th className="px-4 py-2.5">Customer</th><th className="px-4 py-2.5">Date</th><th className="px-4 py-2.5">Employee</th><th className="px-4 py-2.5 text-right">Grand Total</th><th className="px-4 py-2.5">Status</th><th className="px-4 py-2.5 text-right">Actions</th></tr></thead>
            <tbody className="divide-y divide-slate-200">
              {filtered.map((invoice) => <tr key={invoice.id} className="hover:bg-slate-50/70">
                <td className="px-4 py-3 font-semibold text-brand-700">{invoice.number}</td>
                <td className="px-4 py-3 font-medium text-slate-900">{invoice.customer}</td>
                <td className="px-4 py-3 text-slate-600">{dateLabel(invoice.date)}</td>
                <td className="px-4 py-3 text-slate-600">{invoice.employee}</td>
                <td className="px-4 py-3 text-right font-semibold tabular-nums">{money(invoice.total)}</td>
                <td className="px-4 py-3"><span className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-[11px] font-medium ${statusStyle[invoice.status]}`}><span className="size-1.5 rounded-full bg-current" />{invoice.status}</span></td>
                <td className="px-4 py-3"><div className="flex justify-end gap-1.5">
                  <button type="button" title="Edit invoice" aria-label={`Edit ${invoice.number}`} onClick={() => navigate(`/sales/invoices/new?invoiceId=${encodeURIComponent(invoice.id)}`)} className="grid size-7 place-items-center rounded-md bg-blue-50 text-brand-700 hover:bg-blue-100"><Pencil size={14} /></button>
                  <button type="button" title="Print invoice" aria-label={`Print ${invoice.number}`} onClick={() => window.print()} className="grid size-7 place-items-center rounded-md bg-slate-100 text-slate-700 hover:bg-slate-200"><Printer size={14} /></button>
                  <button type="button" title="Export invoice" aria-label={`Export ${invoice.number}`} onClick={() => exportInvoice(invoice)} className="grid size-7 place-items-center rounded-md bg-blue-50 text-brand-700 hover:bg-blue-100"><Download size={14} /></button>
                  <button type="button" title="Delete invoice" aria-label={`Delete ${invoice.number}`} onClick={() => deleteInvoice(invoice)} className="grid size-7 place-items-center rounded-md bg-red-50 text-red-700 hover:bg-red-100"><Trash2 size={14} /></button>
                </div></td>
              </tr>)}
              {filtered.length === 0 && <tr><td colSpan={7} className="px-4 py-12 text-center text-sm text-slate-500"><FileText size={22} className="mx-auto mb-2 text-slate-400" />No invoices match your search.</td></tr>}
            </tbody>
          </table>
        </div>
        <div className="flex items-center justify-between border-t border-slate-200 px-4 py-2.5 text-xs text-slate-500"><span>Showing {filtered.length} of {invoices.length} invoices</span><span>Currency: BHD</span></div>
      </section>
    </div>
  )
}
