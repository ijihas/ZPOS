import { useNavigate } from 'react-router'
import { ArrowRight, ChartColumn } from 'lucide-react'

export default function ReportsPage() {
  const navigate = useNavigate()
  return <div className="mx-auto max-w-5xl space-y-5"><header><h1 className="text-2xl font-bold tracking-tight text-slate-900">Reports</h1><p className="mt-1 text-sm text-slate-500">Choose a report to view and filter.</p></header><button type="button" onClick={() => navigate('/reports/sales')} className="flex w-full max-w-xl items-center gap-4 rounded-xl border border-slate-200 bg-white p-5 text-left shadow-sm transition hover:border-blue-200 hover:shadow"><span className="grid size-11 shrink-0 place-items-center rounded-lg bg-blue-50 text-blue-600"><ChartColumn size={21}/></span><span className="min-w-0 flex-1"><span className="block font-semibold text-slate-900">Sales Report</span><span className="mt-1 block text-sm text-slate-500">Review sales by date, customer, product, payment method, and more.</span></span><span className="inline-flex h-8 items-center gap-2 rounded-lg border border-slate-200 px-3 text-xs font-medium text-slate-700">Open<ArrowRight size={14}/></span></button></div>
}
