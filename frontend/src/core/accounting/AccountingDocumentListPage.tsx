import { useMemo, useState } from 'react'
import { FileText, Plus, Search } from 'lucide-react'
import { useParams } from 'react-router'
import { Button } from '@/shared/ui'
import JournalEntryPage from './JournalEntryPage'

const documentTypes = [
  { key: 'journal', name: 'Journal', plural: 'Journals', columns: ['Journal #', 'Date', 'Reference', 'Debit', 'Credit', 'Status', 'Actions'] },
  { key: 'contra', name: 'Contra', plural: 'Contra Vouchers', columns: ['Contra #', 'Date', 'From Account', 'To Account', 'Amount', 'Status', 'Actions'] },
  { key: 'debit-note', name: 'Debit Note', plural: 'Debit Notes', columns: ['Debit Note #', 'Date', 'Party', 'Reference', 'Amount', 'Status', 'Actions'] },
  { key: 'credit-note', name: 'Credit Note', plural: 'Credit Notes', columns: ['Credit Note #', 'Date', 'Party', 'Reference', 'Amount', 'Status', 'Actions'] },
  { key: 'receipt', name: 'Receipt', plural: 'Receipts', columns: ['Receipt #', 'Date', 'Received From', 'Payment Method', 'Amount', 'Status', 'Actions'] },
  { key: 'payment', name: 'Payment', plural: 'Payments', columns: ['Payment #', 'Date', 'Paid To', 'Payment Method', 'Amount', 'Status', 'Actions'] },
] as const

type DocumentStatus = 'Draft' | 'Posted'
type AccountingDocument = {
  id: string
  number: string
  date: string
  reference: string
  party: string
  paymentMethod: string
  debit: number
  credit: number
  amount: number
  status: DocumentStatus
}

const noDocuments: AccountingDocument[] = []

export default function AccountingDocumentListPage() {
  const { documentType } = useParams()
  const [query, setQuery] = useState('')
  const [status, setStatus] = useState<'All' | DocumentStatus>('All')
  const document = documentTypes.find(item => item.key === documentType)
  const filtered = useMemo(() => noDocuments.filter(item =>
    (status === 'All' || item.status === status)
    && `${item.number} ${item.reference} ${item.party} ${item.paymentMethod}`.toLowerCase().includes(query.toLowerCase()),
  ), [query, status])

  if (!document) {
    return <p role="alert" className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">Unknown accounting document type.</p>
  }
  if (document.key === 'journal') return <JournalEntryPage />

  const columns = document.columns

  return <div className="mx-auto max-w-[1500px] space-y-5">
    <header className="flex flex-wrap items-center justify-between gap-4">
      <div>
        <p className="text-xs text-slate-500">Transaction / Accounting</p>
        <h1 className="mt-1 text-2xl font-bold tracking-tight text-slate-900">{document.plural}</h1>
        <p className="mt-1 text-sm text-slate-500">View and manage {document.plural.toLowerCase()}.</p>
      </div>
      <Button size="sm" disabled title={`${document.name} creation is not connected yet.`}><Plus size={15} /> New {document.name}</Button>
    </header>

    <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-4 py-3">
        <div><h2 className="text-base font-semibold text-slate-900">All {document.plural}</h2><p className="mt-0.5 text-xs text-slate-500">{filtered.length} documents</p></div>
        <div className="flex flex-wrap items-center gap-2">
          <label className="relative">
            <Search size={15} className="absolute start-3 top-1/2 -translate-y-1/2 text-slate-400" />
            <input value={query} onChange={event => setQuery(event.target.value)} placeholder={`Search ${document.name.toLowerCase()}`} className="h-8 w-56 rounded-lg border border-slate-300 ps-9 pe-3 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100" />
          </label>
          <select aria-label={`Filter ${document.plural.toLowerCase()} by status`} value={status} onChange={event => setStatus(event.target.value as 'All' | DocumentStatus)} className="h-8 rounded-lg border border-slate-300 bg-white px-2 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100">
            <option value="All">All statuses</option><option value="Draft">Draft</option><option value="Posted">Posted</option>
          </select>
        </div>
      </div>
      <div className="overflow-x-auto">
        <table className="w-full min-w-[800px] text-left text-sm">
          <thead className="bg-slate-100 text-[11px] font-semibold uppercase tracking-wide text-slate-600"><tr>{columns.map(column => <th key={column} className={`px-4 py-2.5 ${['Debit', 'Credit', 'Amount', 'Actions'].includes(column) ? 'text-right' : ''}`}>{column}</th>)}</tr></thead>
          <tbody>
            {filtered.length === 0 && <tr><td colSpan={columns.length} className="px-4 py-12 text-center text-sm text-slate-500"><FileText size={22} className="mx-auto mb-2 text-slate-400" />No {document.plural.toLowerCase()} to display. Document creation and records are not connected yet.</td></tr>}
          </tbody>
        </table>
      </div>
      <div className="flex items-center justify-between border-t border-slate-200 px-4 py-2.5 text-xs text-slate-500"><span>Showing {filtered.length} of {noDocuments.length} documents</span><span>Currency: BHD</span></div>
    </section>
  </div>
}
