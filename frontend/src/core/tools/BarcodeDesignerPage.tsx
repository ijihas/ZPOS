import { useMemo, useState } from 'react'
import { Check, ChevronDown, Package, Printer, RotateCcw, Tag } from 'lucide-react'
import { Button } from '@/shared/ui'

const products = [
  { name: 'Fresh Milk 1L', code: 'MLK-001', barcode: '6291000001001', price: '0.650' },
  { name: 'Basmati Rice 5KG', code: 'RICE-005', barcode: '6291000001002', price: '4.500' },
  { name: 'Water 500ML', code: 'WTR-500', barcode: '6291000001003', price: '0.150' },
]
const inputClass = 'h-9 w-full rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100'

export default function BarcodeDesignerPage() {
  const [productCode, setProductCode] = useState(products[0].code)
  const [barcodeValue, setBarcodeValue] = useState(products[0].barcode)
  const [format, setFormat] = useState('Code 128')
  const [labelSize, setLabelSize] = useState('50 × 30 mm')
  const [copies, setCopies] = useState('1')
  const [showName, setShowName] = useState(true)
  const [showPrice, setShowPrice] = useState(true)
  const product = products.find(item => item.code === productCode) ?? products[0]
  const bars = useMemo(() => Array.from({ length: barcodeValue ? 54 : 0 }, (_, i) => ((barcodeValue.charCodeAt(i % barcodeValue.length) * (i + 7) + i * 13) % 5) !== 0), [barcodeValue])

  function chooseProduct(code: string) {
    const next = products.find(item => item.code === code) ?? products[0]
    setProductCode(code)
    setBarcodeValue(next.barcode)
  }

  function reset() {
    chooseProduct(products[0].code)
    setFormat('Code 128')
    setLabelSize('50 × 30 mm')
    setCopies('1')
    setShowName(true)
    setShowPrice(true)
  }

  return <div className="mx-auto max-w-6xl space-y-5 pb-8 text-slate-900">
    <header className="flex flex-wrap items-end justify-between gap-4">
      <div>
        <p className="mb-1 text-xs text-slate-500">Tools <span className="px-1">/</span> Barcode Designer</p>
        <h1 className="text-2xl font-bold tracking-tight">Barcode Designer</h1>
        <p className="mt-1 text-sm text-slate-500">Design and print barcode labels for your products.</p>
      </div>
      <div className="flex gap-2 print:hidden">
        <Button size="sm" variant="outline" onClick={reset}><RotateCcw size={15}/>Reset</Button>
        <Button size="sm" onClick={() => window.print()}><Printer size={15}/>Print Labels</Button>
      </div>
    </header>

    <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(320px,0.85fr)]">
      <section className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm print:hidden">
        <div className="mb-4 flex items-center gap-2"><Tag size={18} className="text-blue-600"/><h2 className="text-base font-semibold">Label settings</h2></div>
        <div className="grid gap-3 sm:grid-cols-2">
          <label className="block sm:col-span-2"><span className="mb-1.5 block text-xs font-medium text-slate-600">Product</span><span className="relative block"><Package size={15} className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-slate-500"/><select value={productCode} onChange={event => chooseProduct(event.target.value)} className={`${inputClass} appearance-none pl-9 pr-8`}>{products.map(item => <option key={item.code} value={item.code}>{item.name} · {item.code}</option>)}</select><ChevronDown size={14} className="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-slate-500"/></span></label>
          <label className="block sm:col-span-2"><span className="mb-1.5 block text-xs font-medium text-slate-600">Barcode value</span><input value={barcodeValue} onChange={event => setBarcodeValue(event.target.value)} className={inputClass} placeholder="Enter barcode number"/></label>
          <label className="block"><span className="mb-1.5 block text-xs font-medium text-slate-600">Barcode format</span><select value={format} onChange={event => setFormat(event.target.value)} className={inputClass}><option>Code 128</option><option>EAN-13</option><option>Code 39</option></select></label>
          <label className="block"><span className="mb-1.5 block text-xs font-medium text-slate-600">Label size</span><select value={labelSize} onChange={event => setLabelSize(event.target.value)} className={inputClass}><option>40 × 25 mm</option><option>50 × 30 mm</option><option>60 × 40 mm</option></select></label>
          <label className="block"><span className="mb-1.5 block text-xs font-medium text-slate-600">Number of labels</span><input type="number" min="1" value={copies} onChange={event => setCopies(event.target.value)} className={inputClass}/></label>
        </div>
        <div className="mt-4 flex flex-wrap gap-x-5 gap-y-2 border-t border-slate-100 pt-3">
          <label className="flex cursor-pointer items-center gap-2 text-sm text-slate-700"><input type="checkbox" checked={showName} onChange={event => setShowName(event.target.checked)} className="accent-blue-600"/>Show product name</label>
          <label className="flex cursor-pointer items-center gap-2 text-sm text-slate-700"><input type="checkbox" checked={showPrice} onChange={event => setShowPrice(event.target.checked)} className="accent-blue-600"/>Show selling price</label>
        </div>
      </section>

      <section className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
        <div className="mb-4 flex items-center justify-between"><div><h2 className="text-base font-semibold">Label preview</h2><p className="mt-0.5 text-xs text-slate-500">{labelSize} · {format}</p></div><span className="inline-flex items-center gap-1 rounded-full bg-emerald-50 px-2 py-1 text-[11px] font-medium text-emerald-700"><Check size={12}/>Ready</span></div>
        <div className="flex min-h-64 items-center justify-center rounded-lg border border-dashed border-slate-300 bg-slate-50 p-5">
          <div className="barcode-label w-[270px] rounded-md border border-slate-300 bg-white px-5 py-4 text-center shadow-sm">
            {showName && <p className="truncate text-sm font-semibold text-slate-900">{product.name}</p>}
            <div className="mx-auto mt-3 flex h-14 w-full items-stretch justify-center overflow-hidden" aria-label={`Decorative barcode preview for ${barcodeValue}`}>
              {barcodeValue ? bars.map((dark, index) => <span key={index} className={dark ? 'bg-slate-900' : 'bg-white'} style={{ width: index % 5 === 0 ? 3 : 2, marginRight: index % 4 === 0 ? 1 : 0 }} />) : <span className="self-center text-xs text-slate-400">Enter a barcode value</span>}
            </div>
            <p className="mt-1 font-mono text-xs tracking-[0.18em] text-slate-700">{barcodeValue || '—'}</p>
            {showPrice && <p className="mt-2 text-sm font-bold text-slate-900">BHD {product.price}</p>}
          </div>
        </div>
        <div className="mt-3 flex items-center justify-between text-xs text-slate-500"><span>Copies to print</span><span className="font-semibold text-slate-800">{Math.max(1, Number(copies) || 1)}</span></div>
        <p className="mt-3 text-[11px] leading-4 text-slate-400">Preview bars are illustrative. Use your product barcode value when printing labels.</p>
      </section>
    </div>
    <style>{`@media print { @page { margin: 10mm; } body * { visibility: hidden !important; } .barcode-label, .barcode-label * { visibility: visible !important; } .barcode-label { position: absolute; left: 0; top: 0; box-shadow: none !important; } }`}</style>
  </div>
}
