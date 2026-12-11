import { useState } from 'react'
import { Check, Printer, ReceiptText, Save } from 'lucide-react'
import { Button } from '@/shared/ui'

type PaperWidth = '4 inch' | '3 inch' | '2 inch'

const paperOptions: { value: PaperWidth; detail: string }[] = [
  { value: '4 inch', detail: 'Wide thermal paper' },
  { value: '3 inch', detail: 'Standard thermal paper' },
  { value: '2 inch', detail: 'Compact thermal paper' },
]

export default function PosPage() {
  const [savedSettings] = useState(() => {
    try { return JSON.parse(localStorage.getItem('pos-thermal-invoice-settings') ?? '{}') as Partial<{ paperWidth: PaperWidth; copies: string; showBusiness: boolean; showTax: boolean; showCashier: boolean; footer: string }> }
    catch { return {} }
  })
  const [paperWidth, setPaperWidth] = useState<PaperWidth>(savedSettings.paperWidth ?? '3 inch')
  const [copies, setCopies] = useState(savedSettings.copies ?? '1')
  const [showBusiness, setShowBusiness] = useState(savedSettings.showBusiness ?? true)
  const [showTax, setShowTax] = useState(savedSettings.showTax ?? true)
  const [showCashier, setShowCashier] = useState(savedSettings.showCashier ?? true)
  const [footer, setFooter] = useState(savedSettings.footer ?? 'Thank you for shopping with us!')
  const [message, setMessage] = useState('')
  const previewWidth = paperWidth === '4 inch' ? 'max-w-[340px]' : paperWidth === '3 inch' ? 'max-w-[270px]' : 'max-w-[190px]'
  const printSize = paperWidth === '4 inch' ? '4in 11in' : paperWidth === '3 inch' ? '3in 11in' : '2in 11in'

  const saveSettings = () => {
    localStorage.setItem('pos-thermal-invoice-settings', JSON.stringify({ paperWidth, copies, showBusiness, showTax, showCashier, footer }))
    setMessage('Thermal invoice settings saved on this device.')
  }

  return <div className="mx-auto max-w-6xl space-y-5 pb-8 text-slate-900">
    <header className="flex flex-wrap items-end justify-between gap-4">
      <div>
        <p className="mb-1 text-xs text-slate-500">Tools <span className="px-1">/</span> POS Invoice Settings</p>
        <h1 className="text-2xl font-bold tracking-tight">Thermal Invoice Setup</h1>
        <p className="mt-1 text-sm text-slate-500">Set the paper width and receipt details for your POS thermal printer.</p>
      </div>
      <div className="flex gap-2 print:hidden">
        <Button size="sm" variant="outline" onClick={() => window.print()}><Printer size={15}/>Print Preview</Button>
        <Button size="sm" onClick={saveSettings}><Save size={15}/>Save Settings</Button>
      </div>
    </header>

    {message && <p role="status" className="rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-2 text-xs text-emerald-700">{message}</p>}
    <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(280px,0.72fr)]">
      <section className="space-y-4 rounded-xl border border-slate-200 bg-white p-4 shadow-sm print:hidden">
        <div className="flex items-center gap-2"><ReceiptText size={18} className="text-blue-600"/><h2 className="text-base font-semibold">Paper and print setup</h2></div>
        <fieldset>
          <legend className="mb-2 text-xs font-medium text-slate-600">Thermal paper size</legend>
          <div className="grid gap-2 sm:grid-cols-3">
            {paperOptions.map(option => <button key={option.value} type="button" onClick={() => { setPaperWidth(option.value); setMessage('') }} className={`rounded-lg border p-3 text-left transition ${paperWidth === option.value ? 'border-blue-300 bg-blue-50 ring-1 ring-blue-200' : 'border-slate-200 hover:bg-slate-50'}`}><span className="flex items-center justify-between text-sm font-semibold text-slate-800">{option.value}{paperWidth === option.value && <Check size={15} className="text-blue-600"/>}</span><span className="mt-1 block text-[11px] text-slate-500">{option.detail}</span></button>)}
          </div>
        </fieldset>
        <label className="block max-w-xs"><span className="mb-1.5 block text-xs font-medium text-slate-600">Receipt copies</span><input type="number" min="1" max="5" value={copies} onChange={event => { setCopies(event.target.value); setMessage('') }} className="h-9 w-full rounded-lg border border-slate-300 px-3 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"/></label>
        <div className="border-t border-slate-100 pt-3"><h3 className="mb-2 text-xs font-semibold text-slate-700">Receipt content</h3><div className="grid gap-2 sm:grid-cols-2">
          <Toggle label="Business name and details" checked={showBusiness} onChange={setShowBusiness}/>
          <Toggle label="VAT and tax details" checked={showTax} onChange={setShowTax}/>
          <Toggle label="Cashier name" checked={showCashier} onChange={setShowCashier}/>
        </div></div>
        <label className="block"><span className="mb-1.5 block text-xs font-medium text-slate-600">Footer message</span><input value={footer} onChange={event => { setFooter(event.target.value); setMessage('') }} className="h-9 w-full rounded-lg border border-slate-300 px-3 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100" placeholder="Thank you message"/></label>
      </section>

      <section className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
        <div className="mb-4 flex items-center justify-between"><div><h2 className="text-base font-semibold">Invoice preview</h2><p className="mt-0.5 text-xs text-slate-500">Sample receipt · {paperWidth}</p></div><span className="rounded-full bg-slate-100 px-2 py-1 text-[11px] font-medium text-slate-600">{copies || 1} {Number(copies) === 1 ? 'copy' : 'copies'}</span></div>
        <div className="rounded-lg bg-slate-100 p-4 sm:p-5">
          <article className={`thermal-preview mx-auto w-full ${previewWidth} bg-white p-4 font-mono text-[11px] text-slate-800 shadow-sm`}>
            {showBusiness && <div className="mb-3 text-center"><p className="text-sm font-bold">FRESH MART</p><p className="mt-1 text-[9px] text-slate-500">Manama, Bahrain</p><p className="text-[9px] text-slate-500">VAT Reg. No: 200000000000001</p></div>}
            <div className="border-y border-dashed border-slate-400 py-2"><p>Invoice: SI-2026-000125</p><p>Date: 10 Dec 2026</p>{showCashier && <p>Cashier: Mohammed R</p>}</div>
            <div className="space-y-1 py-2"><div className="flex justify-between font-bold"><span>Item</span><span>Total</span></div><div className="flex justify-between gap-2"><span className="truncate">Fresh Milk 1L × 2</span><span>1.300</span></div><div className="flex justify-between gap-2"><span className="truncate">Water 500ML × 3</span><span>0.450</span></div></div>
            <div className="space-y-1 border-t border-dashed border-slate-400 pt-2"><div className="flex justify-between"><span>Subtotal</span><span>1.750</span></div>{showTax && <div className="flex justify-between"><span>VAT 10%</span><span>0.175</span></div>}<div className="flex justify-between border-t border-slate-300 pt-1 text-sm font-bold"><span>Grand Total</span><span>BHD 1.925</span></div><p className="pt-1">Paid by Cash: 1.925</p></div>
            {footer && <p className="mt-4 break-words text-center text-[9px] text-slate-600">{footer}</p>}
          </article>
        </div>
      </section>
    </div>
    <style>{`@media print { @page { size: ${printSize}; margin: 4mm; } body * { visibility: hidden !important; } .thermal-preview, .thermal-preview * { visibility: visible !important; } .thermal-preview { position: absolute; top: 0; left: 0; width: 100% !important; max-width: none !important; box-shadow: none !important; } }`}</style>
  </div>
}

function Toggle({ label, checked, onChange }: { label: string; checked: boolean; onChange: (value: boolean) => void }) {
  return <label className="flex cursor-pointer items-center gap-2 text-xs text-slate-700"><input type="checkbox" checked={checked} onChange={event => onChange(event.target.checked)} className="size-4 accent-blue-600"/>{label}</label>
}
