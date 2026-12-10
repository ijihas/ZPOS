import { useState } from 'react'
import { Check, FileText, Printer, Save } from 'lucide-react'
import { Button } from '@/shared/ui'

type PaperSize = 'A4' | 'A5'
type InvoiceDesign = { paperSize: PaperSize; orientation: 'Portrait' | 'Landscape'; businessName: string; invoiceTitle: string; showLogo: boolean; showVat: boolean; showPayment: boolean; footer: string }
const defaults: InvoiceDesign = { paperSize: 'A4', orientation: 'Portrait', businessName: 'BusinessHub Trading W.L.L.', invoiceTitle: 'SALES INVOICE', showLogo: true, showVat: true, showPayment: true, footer: 'Thank you for your business.' }
const fieldClass = 'h-9 w-full rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100'

function readSavedDesign(): InvoiceDesign {
  try { return { ...defaults, ...JSON.parse(localStorage.getItem('invoice-print-design') ?? '{}') } as InvoiceDesign }
  catch { return defaults }
}

export default function InvoiceSettingsPage() {
  const [design, setDesign] = useState<InvoiceDesign>(readSavedDesign)
  const [message, setMessage] = useState('')
  const paper = design.paperSize === 'A4' ? 'max-w-[794px]' : 'max-w-[559px]'
  const pageRule = `${design.paperSize} ${design.orientation.toLowerCase()}`
  const update = <K extends keyof InvoiceDesign>(key: K, value: InvoiceDesign[K]) => { setDesign(current => ({ ...current, [key]: value })); setMessage('') }
  const save = () => { localStorage.setItem('invoice-print-design', JSON.stringify(design)); setMessage('Invoice design saved on this device.') }

  return <div className="mx-auto max-w-6xl space-y-5 pb-8 text-slate-900">
    <header className="flex flex-wrap items-end justify-between gap-4">
      <div><p className="mb-1 text-xs text-slate-500">Tools <span className="px-1">/</span> Invoice Settings</p><h1 className="text-2xl font-bold tracking-tight">Invoice Designer</h1><p className="mt-1 text-sm text-slate-500">Set up printable A4 and A5 invoice layouts.</p></div>
      <div className="flex gap-2 print:hidden"><Button size="sm" variant="outline" onClick={() => window.print()}><Printer size={15}/>Print Preview</Button><Button size="sm" onClick={save}><Save size={15}/>Save Design</Button></div>
    </header>
    {message && <p role="status" className="rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-2 text-xs text-emerald-700">{message}</p>}
    <div className="grid items-start gap-4 xl:grid-cols-[300px_minmax(0,1fr)]">
      <section className="space-y-4 rounded-xl border border-slate-200 bg-white p-4 shadow-sm print:hidden">
        <div className="flex items-center gap-2"><FileText size={18} className="text-blue-600"/><h2 className="text-base font-semibold">Page and content</h2></div>
        <fieldset><legend className="mb-2 text-xs font-medium text-slate-600">Paper size</legend><div className="grid grid-cols-2 gap-2">{(['A4', 'A5'] as const).map(size => <button type="button" key={size} onClick={() => update('paperSize', size)} className={`rounded-lg border px-3 py-2.5 text-left ${design.paperSize === size ? 'border-blue-300 bg-blue-50 text-blue-700 ring-1 ring-blue-200' : 'border-slate-200 text-slate-700 hover:bg-slate-50'}`}><span className="flex items-center justify-between text-sm font-semibold">{size}{design.paperSize === size && <Check size={14}/>}</span><span className="mt-0.5 block text-[10px] text-slate-500">{size === 'A4' ? '210 × 297 mm' : '148 × 210 mm'}</span></button>)}</div></fieldset>
        <label className="block"><span className="mb-1.5 block text-xs font-medium text-slate-600">Orientation</span><select value={design.orientation} onChange={event => update('orientation', event.target.value as InvoiceDesign['orientation'])} className={fieldClass}><option>Portrait</option><option>Landscape</option></select></label>
        <label className="block"><span className="mb-1.5 block text-xs font-medium text-slate-600">Business name</span><input value={design.businessName} onChange={event => update('businessName', event.target.value)} className={fieldClass}/></label>
        <label className="block"><span className="mb-1.5 block text-xs font-medium text-slate-600">Invoice heading</span><input value={design.invoiceTitle} onChange={event => update('invoiceTitle', event.target.value)} className={fieldClass}/></label>
        <div className="space-y-2 border-t border-slate-100 pt-3"><p className="text-xs font-semibold text-slate-700">Show on invoice</p><Toggle label="Business logo area" checked={design.showLogo} onChange={value => update('showLogo', value)}/><Toggle label="VAT breakdown" checked={design.showVat} onChange={value => update('showVat', value)}/><Toggle label="Payment details" checked={design.showPayment} onChange={value => update('showPayment', value)}/></div>
        <label className="block"><span className="mb-1.5 block text-xs font-medium text-slate-600">Footer message</span><textarea rows={2} value={design.footer} onChange={event => update('footer', event.target.value)} className="w-full resize-y rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-800 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"/></label>
      </section>

      <section className="rounded-xl border border-slate-200 bg-slate-100 p-3 shadow-sm sm:p-5 print:border-0 print:bg-white print:p-0 print:shadow-none">
        <div className="mb-3 flex items-center justify-between print:hidden"><div><h2 className="text-base font-semibold">Invoice preview</h2><p className="mt-0.5 text-xs text-slate-500">{design.paperSize} · {design.orientation}</p></div><span className="rounded-full bg-white px-2 py-1 text-[11px] font-medium text-slate-600">Preview</span></div>
        <article className={`invoice-paper ${paper} mx-auto min-h-[700px] w-full bg-white p-6 text-slate-800 shadow-md sm:p-9 print:min-h-0 print:max-w-none print:p-0 print:shadow-none`}>
          <div className="flex items-start justify-between gap-5 border-b-2 border-blue-600 pb-5">
            <div className="flex min-w-0 items-start gap-3">{design.showLogo && <div className="grid size-12 shrink-0 place-items-center rounded-lg bg-blue-600 text-white"><FileText size={23}/></div>}<div className="min-w-0"><h3 className="truncate text-lg font-bold">{design.businessName || 'Business name'}</h3><p className="mt-1 text-xs text-slate-500">Manama, Kingdom of Bahrain</p><p className="text-xs text-slate-500">+973 1700 0000 · accounts@example.com</p><p className="text-xs text-slate-500">VAT Reg. No. 200000000000001</p></div></div>
            <div className="shrink-0 text-right"><h4 className="text-xl font-bold tracking-wide text-blue-700">{design.invoiceTitle || 'INVOICE'}</h4><p className="mt-2 text-xs text-slate-500">Invoice No. <b className="text-slate-800">SI-2026-000125</b></p><p className="text-xs text-slate-500">Date <b className="text-slate-800">10 Dec 2026</b></p><p className="text-xs text-slate-500">Due Date <b className="text-slate-800">10 Dec 2026</b></p></div>
          </div>
          <div className="my-5 grid grid-cols-2 gap-4 text-xs"><div><p className="mb-1 font-semibold uppercase tracking-wide text-slate-500">Bill To</p><p className="font-semibold text-slate-900">Al Noor Supermarket W.L.L.</p><p className="mt-1 text-slate-500">Building 125, Road 2403</p><p className="text-slate-500">Muharraq, Bahrain</p></div><div className="text-right"><p className="mb-1 font-semibold uppercase tracking-wide text-slate-500">Sales Details</p><p>Salesperson: <b>Mohammed R</b></p><p className="mt-1">Currency: <b>BHD</b></p></div></div>
          <div className="overflow-x-auto"><table className="w-full min-w-[440px] border-collapse text-left text-xs"><thead><tr className="border-y border-slate-200 bg-slate-50 text-[10px] uppercase tracking-wide text-slate-500"><th className="px-2 py-2">#</th><th className="px-2 py-2">Description</th><th className="px-2 py-2 text-right">Qty</th><th className="px-2 py-2 text-right">Rate</th><th className="px-2 py-2 text-right">Amount</th></tr></thead><tbody><tr className="border-b border-slate-100"><td className="px-2 py-3">1</td><td className="px-2 py-3 font-medium">Fresh Milk 1L</td><td className="px-2 py-3 text-right">10</td><td className="px-2 py-3 text-right">0.650</td><td className="px-2 py-3 text-right">6.500</td></tr><tr className="border-b border-slate-100"><td className="px-2 py-3">2</td><td className="px-2 py-3 font-medium">Basmati Rice 5KG</td><td className="px-2 py-3 text-right">2</td><td className="px-2 py-3 text-right">4.500</td><td className="px-2 py-3 text-right">9.000</td></tr><tr className="border-b border-slate-100"><td className="px-2 py-3">3</td><td className="px-2 py-3 font-medium">Water 500ML</td><td className="px-2 py-3 text-right">5</td><td className="px-2 py-3 text-right">0.150</td><td className="px-2 py-3 text-right">0.750</td></tr></tbody></table></div>
          <div className="mt-5 flex justify-end"><div className="w-full max-w-[240px] space-y-2 text-xs"><Summary label="Subtotal" value="16.250"/>{design.showVat && <Summary label="VAT (10%)" value="1.625"/>}<div className="flex justify-between border-t border-slate-200 pt-2 text-sm font-bold text-blue-700"><span>Grand Total</span><span>BHD 17.875</span></div></div></div>
          {design.showPayment && <div className="mt-5 rounded-lg bg-slate-50 p-3 text-xs"><p className="font-semibold">Payment Details</p><p className="mt-1 text-slate-600">Payment method: Cash <span className="mx-2">·</span> Amount paid: BHD 17.875</p></div>}
          {design.footer && <p className="mt-8 border-t border-slate-200 pt-3 text-center text-[10px] text-slate-500">{design.footer}</p>}
        </article>
      </section>
    </div>
    <style>{`@media print { @page { size: ${pageRule}; margin: 12mm; } body * { visibility: hidden !important; } .invoice-paper, .invoice-paper * { visibility: visible !important; } .invoice-paper { position: absolute; top: 0; left: 0; width: 100% !important; } }`}</style>
  </div>
}

function Toggle({ label, checked, onChange }: { label: string; checked: boolean; onChange: (value: boolean) => void }) { return <label className="flex cursor-pointer items-center gap-2 text-xs text-slate-700"><input type="checkbox" checked={checked} onChange={event => onChange(event.target.checked)} className="size-4 accent-blue-600"/>{label}</label> }
function Summary({ label, value }: { label: string; value: string }) { return <div className="flex justify-between text-slate-600"><span>{label}</span><span>{value}</span></div> }
