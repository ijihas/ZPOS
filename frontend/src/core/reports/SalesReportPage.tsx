import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { ArrowLeft, CalendarDays, ChevronDown, Eye, RotateCcw, Search } from 'lucide-react'
import { Button } from '@/shared/ui'

type Range = 'Today' | 'Yesterday' | 'This Week' | 'This Month' | 'Last Month' | 'Custom'
const dateString = (date: Date) => `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`
const monthRange = (date: Date) => ({ from: dateString(new Date(date.getFullYear(), date.getMonth(), 1)), to: dateString(new Date(date.getFullYear(), date.getMonth() + 1, 0)) })
const selectClass = 'h-9 w-full rounded-lg border border-slate-300 bg-white px-2.5 text-xs text-slate-700 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100'

export default function SalesReportPage() {
  const navigate = useNavigate()
  const initial = monthRange(new Date(2026, 11, 10))
  const [fromDate, setFromDate] = useState(initial.from)
  const [toDate, setToDate] = useState(initial.to)
  const [range, setRange] = useState<Range>('This Month')
  const [moreOpen, setMoreOpen] = useState(false)
  const [preview, setPreview] = useState(false)
  const [filters, setFilters] = useState({ branch: 'All Branches', customer: 'All Customers', salesperson: 'All Salespersons', payment: 'All Payment Methods', status: 'All Statuses', category: 'All Categories', product: 'All Products', customerGroup: 'All Customer Groups' })
  const changeFilter = (key: keyof typeof filters, value: string) => setFilters(current => ({ ...current, [key]: value }))

  useEffect(() => {
    if (!preview) return
    const timer = window.setTimeout(() => window.print(), 150)
    return () => window.clearTimeout(timer)
  }, [preview])

  const chooseRange = (preset: Range) => {
    setRange(preset)
    const today = new Date(2026, 11, 10)
    let from = new Date(today)
    let to = new Date(today)
    if (preset === 'Yesterday') { from.setDate(today.getDate() - 1); to = new Date(from) }
    if (preset === 'This Week') { from.setDate(today.getDate() - today.getDay() + 1); to.setDate(from.getDate() + 6) }
    if (preset === 'This Month') { ({ from, to } = { from: new Date(today.getFullYear(), today.getMonth(), 1), to: new Date(today.getFullYear(), today.getMonth() + 1, 0) }) }
    if (preset === 'Last Month') { from = new Date(today.getFullYear(), today.getMonth() - 1, 1); to = new Date(today.getFullYear(), today.getMonth(), 0) }
    if (preset !== 'Custom') { setFromDate(dateString(from)); setToDate(dateString(to)) }
  }

  const reset = () => {
    setFilters({ branch: 'All Branches', customer: 'All Customers', salesperson: 'All Salespersons', payment: 'All Payment Methods', status: 'All Statuses', category: 'All Categories', product: 'All Products', customerGroup: 'All Customer Groups' })
    chooseRange('This Month')
    setMoreOpen(false)
    setPreview(false)
  }

  const field = (label: string, key: keyof typeof filters, options: string[], searchable = false) => <label key={key} className="block min-w-0"><span className="mb-1.5 block text-xs font-medium text-slate-600">{label}</span><span className="relative block">{searchable && <Search size={15} className="absolute left-2.5 top-1/2 -translate-y-1/2 text-slate-500"/>}<select value={filters[key]} onChange={event => changeFilter(key, event.target.value)} className={`${selectClass} ${searchable ? 'pl-8' : ''}`}>{options.map(option => <option key={option}>{option}</option>)}</select><ChevronDown size={14} className="pointer-events-none absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-500"/></span></label>

  return <div className="mx-auto max-w-[1120px] space-y-4 pb-20 text-slate-900 print:max-w-none print:space-y-0 print:pb-0">
    <header className="print:hidden"><div className="mb-2 flex flex-wrap items-center gap-4 text-xs"><button type="button" onClick={() => navigate('/reports')} className="inline-flex items-center gap-2 font-medium text-blue-600 hover:text-blue-700"><ArrowLeft size={16}/>Back to Reports</button><span className="text-slate-400">Reports&nbsp; / &nbsp;Sales Report</span></div><h1 className="text-2xl font-bold tracking-tight">Sales Report</h1><p className="mt-1 text-xs text-slate-500">Select the conditions below to generate your report</p></header>
    <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm print:hidden">
      <div className="space-y-4 p-4 sm:p-5">
        <div><h2 className="text-base font-semibold">Report Conditions</h2><p className="mt-1 text-xs text-slate-500">Choose the required filters before previewing the report</p></div>
        <div><h3 className="mb-2.5 text-sm font-semibold">Report Period</h3><div className="grid gap-3 md:grid-cols-2"><DateField label="From Date *" value={fromDate} onChange={value => { setFromDate(value); setRange('Custom') }}/><DateField label="To Date *" value={toDate} onChange={value => { setToDate(value); setRange('Custom') }}/></div><div className="mt-2 flex flex-wrap gap-1.5">{(['Today', 'Yesterday', 'This Week', 'This Month', 'Last Month', 'Custom'] as Range[]).map(item => <button key={item} type="button" onClick={() => chooseRange(item)} className={`h-8 rounded-lg border px-2.5 text-xs transition ${range === item ? 'border-blue-200 bg-blue-50 font-medium text-blue-600' : 'border-slate-200 text-slate-500 hover:bg-slate-50'}`}>{item}</button>)}</div></div>
        <div><h3 className="mb-2.5 text-sm font-semibold">Business Conditions</h3><div className="grid gap-x-4 gap-y-2.5 md:grid-cols-2">{field('Branch', 'branch', ['All Branches', 'Main Branch', 'Muharraq Branch'])}{field('Customer', 'customer', ['All Customers', 'Al Noor Supermarket W.L.L.', 'Walk-in Customer', 'Fatima Trading Co.'], true)}{field('Salesperson', 'salesperson', ['All Salespersons', 'Mohammed R', 'Aisha K', 'Sarah M'], true)}{field('Payment Method', 'payment', ['All Payment Methods', 'Cash', 'Card', 'BenefitPay', 'Bank Transfer', 'Credit'])}{field('Invoice Status', 'status', ['All Statuses', 'Draft', 'Posted'])}{field('Product Category', 'category', ['All Categories', 'Dairy', 'Grocery', 'Beverages', 'Bakery'])}{field('Product', 'product', ['All Products', 'Fresh Milk 1L', 'Basmati Rice 5KG', 'Water 500ML'], true)}{field('Customer Group', 'customerGroup', ['All Customer Groups', 'Retail', 'Wholesale', 'VIP'])}</div></div>
        <div className="border-t border-slate-200 pt-3"><button type="button" aria-expanded={moreOpen} onClick={() => setMoreOpen(value => !value)} className="flex w-full items-center justify-between text-left"><span className="text-sm font-semibold">More Conditions</span><span className="flex items-center gap-2 text-xs text-slate-500">Optional filters<ChevronDown size={15} className={moreOpen ? 'rotate-180 transition-transform' : 'transition-transform'}/></span></button>{moreOpen && <div className="mt-3 grid gap-3 md:grid-cols-2"><FieldText label="Invoice Number" placeholder="Enter invoice number"/><FieldText label="Minimum Total (BHD)" placeholder="0.000" type="number"/><FieldText label="Maximum Total (BHD)" placeholder="0.000" type="number"/></div>}</div>
      </div>
      <footer className="flex flex-wrap items-center justify-between gap-3 border-t border-slate-200 px-4 py-3 sm:px-5"><p className="text-[11px] text-slate-500">Required fields are marked with an asterisk</p><div className="flex flex-wrap justify-end gap-2"><Button size="sm" variant="outline" onClick={reset}><RotateCcw size={14}/>Reset Conditions</Button><Button size="sm" onClick={() => setPreview(true)}><Eye size={14}/>Preview Report</Button></div></footer>
    </section>
    {preview && <section className="sales-report-print-area overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm print:overflow-visible print:rounded-none print:border-0 print:shadow-none"><div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-5 py-4 print:border-b-2"><div><h2 className="font-semibold">Sales Report</h2><p className="mt-1 text-xs text-slate-500">{fromDate} to {toDate} · Preview data</p></div><div className="rounded-lg bg-blue-50 px-3 py-2 text-sm font-semibold text-blue-700 print:bg-transparent print:p-0">Total Sales: BHD 17.875</div></div><div className="overflow-x-auto print:overflow-visible"><table className="w-full min-w-[700px] text-left text-sm print:min-w-0"><thead className="bg-slate-50 text-xs font-semibold text-slate-500 print:bg-slate-100"><tr>{['Invoice #', 'Date', 'Customer', 'Payment Method', 'Status', 'Total (BHD)'].map(label => <th key={label} className="px-4 py-3">{label}</th>)}</tr></thead><tbody className="divide-y divide-slate-100"><tr><td className="px-4 py-3 font-medium text-blue-700">SI-2026-000125</td><td className="px-4 py-3">10 Dec 2026</td><td className="px-4 py-3">Al Noor Supermarket W.L.L.</td><td className="px-4 py-3">Cash</td><td className="px-4 py-3">Posted</td><td className="px-4 py-3 text-right tabular-nums">17.875</td></tr></tbody></table></div></section>}
  </div>
}

function DateField({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) { return <label className="block"><span className="mb-1.5 block text-xs font-medium text-slate-600">{label}</span><span className="relative block"><input type="date" value={value} onChange={event => onChange(event.target.value)} className={`${selectClass} pr-9`}/><CalendarDays size={15} className="pointer-events-none absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-500"/></span></label> }
function FieldText({ label, placeholder, type = 'text' }: { label: string; placeholder: string; type?: string }) { return <label className="block"><span className="mb-1.5 block text-xs font-medium text-slate-600">{label}</span><input type={type} placeholder={placeholder} className={selectClass}/></label> }
