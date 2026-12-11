import { useEffect, useState, type Dispatch, type ReactNode, type SetStateAction } from 'react'
import { useNavigate, useOutletContext, useSearchParams } from 'react-router'
import { ArrowLeft, Barcode, Banknote, Building2, CalendarDays, Check, ChevronDown, CreditCard, Database, FileText, Gift, Landmark, Menu, MoreHorizontal, Paperclip, Plus, Printer, Search, ShoppingCart, Tag, Trash2, Upload, UserRound, UsersRound } from 'lucide-react'
import { Button } from '@/shared/ui'
import { createInvoiceId, getInvoice, nextInvoiceNumber, saveInvoice } from './invoiceStore'

type Product = { id: number; name: string; sku: string; unit: string; price: number; vat: number }
type InvoiceLine = Product & { quantity: number; freeQuantity: number; discount: number }

const products: Product[] = [
  { id: 1, name: 'Fresh Milk 1L', sku: 'MLK-001', unit: 'Pcs', price: 0.65, vat: 10 },
  { id: 2, name: 'Basmati Rice 5KG', sku: 'RICE-005', unit: 'Bag', price: 4.5, vat: 10 },
  { id: 3, name: 'Water 500ML', sku: 'WTR-500', unit: 'Pcs', price: 0.15, vat: 10 },
  { id: 4, name: 'Olive Oil 1L', sku: 'OIL-100', unit: 'Bottle', price: 3.25, vat: 10 },
  { id: 5, name: 'Arabic Bread', sku: 'BRD-010', unit: 'Pack', price: 0.4, vat: 10 },
]

const initialLines: InvoiceLine[] = [
  { ...products[0], quantity: 10, freeQuantity: 1, discount: 0 },
  { ...products[1], quantity: 2, freeQuantity: 0, discount: 0 },
  { ...products[2], quantity: 5, freeQuantity: 0, discount: 0 },
]

const currency = (amount: number) => amount.toFixed(3)

export default function SalesInvoicePage() {
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const selectedInvoice = searchParams.get('invoiceId') ? getInvoice(searchParams.get('invoiceId')!) : undefined
  const { sidebarVisible, setSidebarVisible } = useOutletContext<{ sidebarVisible: boolean; setSidebarVisible: Dispatch<SetStateAction<boolean>> }>()
  useEffect(() => {
    setSidebarVisible(false)
    return () => setSidebarVisible(true)
  }, [setSidebarVisible])

  const [recordId, setRecordId] = useState(() => selectedInvoice?.id ?? createInvoiceId())
  const [invoiceNumber, setInvoiceNumber] = useState(() => selectedInvoice?.number ?? nextInvoiceNumber())
  const [lines, setLines] = useState(initialLines)
  const [search, setSearch] = useState('')
  const [showProductGrid, setShowProductGrid] = useState(false)
  const [customer, setCustomer] = useState(selectedInvoice?.customer ?? 'Al Noor Supermarket W.L.L.')
  const [salesType, setSalesType] = useState('Retail')
  const [employee, setEmployee] = useState(selectedInvoice?.employee ?? 'Mohammed R')
  const [invoiceDate, setInvoiceDate] = useState(selectedInvoice?.date ?? '2026-12-10')
  const [warehouse, setWarehouse] = useState('Main Warehouse - Muharraq')
  const [currencyCode, setCurrencyCode] = useState('BHD')
  const [pricingMode, setPricingMode] = useState<'inclusive' | 'exclusive'>('exclusive')
  const [billDiscount, setBillDiscount] = useState('0')
  const [discountType, setDiscountType] = useState<'%' | 'BHD'>('%')
  const [charge, setCharge] = useState(0)
  const [payments, setPayments] = useState<Record<string, { selected: boolean; amount: string }>>({
    Cash: { selected: true, amount: '17.875' },
    Card: { selected: false, amount: '0.000' },
    BenefitPay: { selected: false, amount: '0.000' },
    'Google Pay': { selected: false, amount: '0.000' },
    'Bank Transfer': { selected: false, amount: '0.000' },
    Credit: { selected: false, amount: '0.000' },
  })
  const [creditPaymentEnabled, setCreditPaymentEnabled] = useState(false)
  const [notes, setNotes] = useState('')
  const [status, setStatus] = useState<'Draft' | 'Posted'>(selectedInvoice?.status ?? 'Draft')
  const [message, setMessage] = useState('')
  const [showAttachments, setShowAttachments] = useState(false)

  const subtotal = lines.reduce((sum, line) => sum + line.price * line.quantity * (1 - Math.min(100, Math.max(0, line.discount)) / 100), 0)
  const discountAmount = discountType === '%' ? subtotal * (Number(billDiscount || 0) / 100) : Number(billDiscount || 0)
  const taxable = Math.max(0, subtotal - discountAmount + charge)
  const vatRate = (lines[0]?.vat ?? 10) / 100
  const vatAmount = pricingMode === 'inclusive' ? taxable * vatRate / (1 + vatRate) : taxable * vatRate
  const total = pricingMode === 'inclusive' ? taxable : taxable + vatAmount
  const paid = Object.values(payments).reduce((sum, payment) => sum + (payment.selected ? Number(payment.amount || 0) : 0), 0)
  const balance = Math.max(0, total - paid)

  const matches = products.filter((product) => `${product.name} ${product.sku}`.toLowerCase().includes(search.toLowerCase()))

  const updateLine = (id: number, changes: Partial<InvoiceLine>) => setLines((items) => items.map((line) => line.id === id ? { ...line, ...changes } : line))
  const addProduct = (product: Product) => {
    setLines((items) => {
      const existing = items.find((line) => line.id === product.id)
      return existing ? items.map((line) => line.id === product.id ? { ...line, quantity: line.quantity + 1 } : line) : [...items, { ...product, quantity: 1, freeQuantity: 0, discount: 0 }]
    })
    setSearch('')
    setShowProductGrid(false)
  }
  const updatePayment = (method: string, changes: Partial<{ selected: boolean; amount: string }>) => setPayments((items) => ({ ...items, [method]: { ...items[method], ...changes } }))
  const toggleCreditPayment = (enabled: boolean) => {
    setCreditPaymentEnabled(enabled)
    if (!enabled) updatePayment('Credit', { selected: false, amount: '0.000' })
  }

  const saveCurrentInvoice = (nextStatus: 'Draft' | 'Posted') => {
    saveInvoice({ id: recordId, number: invoiceNumber, customer, date: invoiceDate, employee, total, status: nextStatus })
    setStatus(nextStatus)
  }
  const saveDraft = () => {
    saveCurrentInvoice('Draft')
    setMessage('Draft saved locally for this preview.')
  }
  const postInvoice = () => {
    saveCurrentInvoice('Posted')
    setMessage('Invoice posted in this preview.')
  }
  const saveAndStartNewInvoice = () => {
    saveCurrentInvoice('Draft')
    setRecordId(createInvoiceId())
    setInvoiceNumber(nextInvoiceNumber())
    setLines(initialLines)
    setCustomer('Al Noor Supermarket W.L.L.')
    setInvoiceDate('2026-12-10')
    setEmployee('Mohammed R')
    setNotes('')
    setCreditPaymentEnabled(false)
    updatePayment('Credit', { selected: false, amount: '0.000' })
    setStatus('Draft')
    setMessage('Invoice saved. A new invoice is ready.')
  }

  return (
    <div className="-m-8 flex min-h-full flex-col bg-[#f5f7fb] text-slate-900">
      <header className="border-b border-slate-200 bg-white px-4 py-3">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center gap-3">
            <button type="button" onClick={() => setSidebarVisible((visible) => !visible)} aria-label={sidebarVisible ? 'Hide navigation menu' : 'Show navigation menu'} className="grid size-8 place-items-center rounded-lg border border-slate-200 text-slate-600 hover:bg-slate-50"><Menu size={16} /></button>
            <button type="button" onClick={() => navigate('/sales/invoices')} aria-label="Back to sales invoices" className="grid size-8 place-items-center rounded-lg text-slate-600 hover:bg-slate-100"><ArrowLeft size={18} /></button>
            <h1 className="text-xl font-bold">Sales Invoice</h1>
            <span className="text-sm text-slate-500">{invoiceNumber}</span>
            <span className={`rounded-md px-2 py-1 text-[11px] font-medium ${status === 'Posted' ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-600'}`}>{status}</span>
          </div>
          <div className="flex flex-wrap items-center gap-1.5">
            <Button size="sm" variant="outline" onClick={() => navigate('/sales/invoices')}>Cancel</Button>
            <Button size="sm" variant="outline" onClick={saveDraft}>Save Draft</Button>
            <Button size="sm" variant="outline" onClick={saveAndStartNewInvoice}><Plus size={13}/>Save &amp; New</Button>
            <Button size="sm" onClick={postInvoice}>Post Invoice</Button>
            <Button size="sm" variant="outline" aria-label="More actions" onClick={() => setMessage('Additional invoice actions will be available when invoice storage is connected.')}><MoreHorizontal size={16}/></Button>
          </div>
        </div>
        <nav className="mt-3 flex gap-5 overflow-x-auto border-b border-slate-200">
          <button type="button" className="flex h-9 shrink-0 items-center gap-1.5 border-b-2 border-brand-600 px-2 text-xs font-semibold text-brand-600"><FileText size={14}/>Invoice</button>
          <button type="button" onClick={() => setShowAttachments((value) => !value)} className={`flex h-9 shrink-0 items-center gap-1.5 border-b-2 px-2 text-xs ${showAttachments ? 'border-brand-600 font-semibold text-brand-600' : 'border-transparent text-slate-500 hover:text-slate-800'}`}><Paperclip size={14}/>Attachments <span className="rounded bg-slate-100 px-1.5">0</span></button>
        </nav>
      </header>

      <div className="flex-1 px-2 py-4 lg:px-4">
        {message && <div role="status" className="mb-4 flex items-center justify-between rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800"><span className="flex items-center gap-2"><Check size={16} />{message}</span><button onClick={() => setMessage('')} aria-label="Dismiss message">×</button></div>}
        {showAttachments && <div className="mb-4 flex items-center gap-3 rounded-xl border border-dashed border-slate-300 bg-white p-4 text-sm text-slate-600"><Upload size={18} className="text-brand-600" /> Attachments are available when invoice storage is connected.</div>}
        <div className="grid grid-cols-[minmax(0,1fr)_250px] items-start gap-2">
          <div className="space-y-4">
            <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <div className="grid gap-x-4 gap-y-2 md:grid-cols-2 xl:grid-cols-3">
                <Field label="Customer" required icon={<UserRound size={17} />}><select value={customer} onChange={(event) => setCustomer(event.target.value)} className={selectClass}><option>Al Noor Supermarket W.L.L.</option><option>Walk-in Customer</option><option>Fatima Trading Co.</option></select></Field>
                <Field label="Sales Type" required icon={<Tag size={17} />}><select value={salesType} onChange={(event) => setSalesType(event.target.value)} className={selectClass}><option>Retail</option><option>Wholesale</option><option>Online</option></select></Field>
                <Field label="Employee" icon={<UsersRound size={17} />}><select value={employee} onChange={(event) => setEmployee(event.target.value)} className={selectClass}><option>Mohammed R</option><option>Aisha K</option><option>Sarah M</option></select></Field>
                <Field label="Invoice Date" required icon={<CalendarDays size={17} />}><input type="date" value={invoiceDate} onChange={(event) => setInvoiceDate(event.target.value)} className={inputClass} /></Field>
                <Field label="Warehouse" required icon={<Building2 size={17} />}><select value={warehouse} onChange={(event) => setWarehouse(event.target.value)} className={selectClass}><option>Main Warehouse - Muharraq</option><option>Manama Branch</option><option>Riffa Store</option></select></Field>
                <Field label="Currency" required icon={<Database size={17} />}><select value={currencyCode} onChange={(event) => setCurrencyCode(event.target.value)} className={selectClass}><option value="BHD">BHD - Bahraini Dinar</option><option value="SAR">SAR - Saudi Riyal</option><option value="INR">INR - Indian Rupee</option></select></Field>
              </div>
              <div className="mt-5 flex flex-wrap items-center gap-x-6 gap-y-2 border-t border-slate-100 pt-4">
                <span className="text-sm font-semibold text-slate-700">Pricing Mode</span>
                <label className="inline-flex cursor-pointer items-center gap-2 text-sm"><input type="radio" name="pricing" checked={pricingMode === 'inclusive'} onChange={() => setPricingMode('inclusive')} className="size-4 accent-blue-600" /> VAT Inclusive</label>
                <label className="inline-flex cursor-pointer items-center gap-2 text-sm"><input type="radio" name="pricing" checked={pricingMode === 'exclusive'} onChange={() => setPricingMode('exclusive')} className="size-4 accent-blue-600" /> VAT Exclusive</label>
              </div>
            </section>

            <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
              <div className="flex flex-wrap items-center gap-4 px-5 py-4">
                <h2 className="mr-auto flex items-center gap-2 text-base font-bold"><ShoppingCart size={18} className="text-brand-600" /> Invoice Items</h2>
                <Pill icon={<Database size={14} />}>Items: {lines.length}</Pill>
                <Pill icon={<Barcode size={14} />}>Qty: {lines.reduce((sum, line) => sum + line.quantity, 0)}</Pill>
                <Pill icon={<Gift size={14} />}>Free Qty: {lines.reduce((sum, line) => sum + line.freeQuantity, 0)}</Pill>
              </div>
              <div className="flex min-w-0 flex-nowrap items-center gap-2 overflow-x-auto border-y border-slate-200 bg-white p-3">
                <label className="relative min-w-48 flex-1">
                  <Search size={17} className="absolute start-3 top-1/2 -translate-y-1/2 text-slate-400" />
                  <input value={search} onChange={(event) => setSearch(event.target.value)} onKeyDown={(event) => { if (event.key === 'Enter' && matches[0]) addProduct(matches[0]) }} placeholder="Search product, SKU or barcode" className="h-8 w-full rounded-lg border border-slate-300 ps-9 pe-3 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100" />
                </label>
                <Button size="sm" variant="outline" disabled title="Quotation, Sales Order, and Delivery Note data is not connected yet." aria-label="Get Items From unavailable until source document modules are connected"><Database size={14} /> Get Items From <ChevronDown size={12} /></Button>
                <Button size="sm" onClick={() => setShowProductGrid((visible) => !visible)}><Plus size={14} /> Add Item</Button>
                <Button size="sm" variant="outline" onClick={() => setMessage('Import is a preview-only action.') }><Upload size={14} /> Import</Button>
                <Button size="sm" variant="outline" onClick={() => setLines([])}><Trash2 size={13} className="text-red-600" /> Clear</Button>
              </div>
              {search && <div className="border-b border-slate-100 bg-blue-50/40 px-4 py-2 text-xs text-slate-600">Matching products: {matches.map((item) => <button key={item.id} type="button" onClick={() => addProduct(item)} className="ms-2 rounded bg-white px-2 py-1 font-medium text-brand-700 shadow-sm">{item.name} · {item.sku}</button>)}</div>}
              {showProductGrid && <div className="border-b border-slate-200 bg-slate-50 p-4">
                <div className="mb-3 flex items-center justify-between"><div><h3 className="text-sm font-semibold text-slate-900">Choose a product</h3><p className="mt-0.5 text-xs text-slate-500">Select an item to add it to this invoice.</p></div><button type="button" onClick={() => setShowProductGrid(false)} className="rounded-md px-2 py-1 text-xs font-medium text-slate-600 hover:bg-slate-200">Close</button></div>
                <div className="grid grid-cols-2 gap-1.5 sm:grid-cols-3 xl:grid-cols-4">
                  {matches.map((product) => <button key={product.id} type="button" onClick={() => addProduct(product)} className="flex min-h-16 items-center gap-1.5 rounded-lg border border-slate-200 bg-white p-2 text-left transition hover:border-brand-300 hover:bg-blue-50/50 focus-visible:outline-2 focus-visible:outline-brand-500"><span className="grid size-8 shrink-0 place-items-center rounded-md bg-blue-50 text-brand-700"><PackageIcon /></span><span className="min-w-0 flex-1"><span className="block truncate text-[11px] font-semibold text-slate-900">{product.name}</span><span className="mt-0.5 block text-[10px] text-slate-500">{product.sku}</span><span className="mt-0.5 block text-[11px] font-semibold text-brand-700">{currencyCode} {currency(product.price)}</span></span><Plus size={13} className="shrink-0 text-brand-700" /></button>)}
                  {matches.length === 0 && <p className="col-span-full py-6 text-center text-sm text-slate-500">No products match your search.</p>}
                </div>
              </div>}
              <div className="overflow-x-auto">
                <table className="w-[894px] min-w-[894px] table-fixed text-left text-[13px]">
                  <colgroup><col className="w-[40px]" /><col className="w-[280px]" /><col className="w-[78px]" /><col className="w-[68px]" /><col className="w-[64px]" /><col className="w-[52px]" /><col className="w-[70px]" /><col className="w-[62px]" /><col className="w-[54px]" /><col className="w-[68px]" /><col className="w-[58px]" /></colgroup>
                  <thead className="bg-slate-100 text-[11px] font-semibold text-slate-700"><tr>{['#', 'Product', 'SKU / Barcode', 'Unit', 'Qty', 'Free Qty', 'Rate', 'Disc %', 'VAT %', 'Total', 'Actions'].map((label) => <th key={label} className="px-1 py-2">{label}</th>)}</tr></thead>
                  <tbody className="divide-y divide-slate-200">
                    {lines.map((line, index) => {
                      const rowTotal = line.price * line.quantity * (1 - line.discount / 100)
                      return <tr key={line.id}>
                        <td className="w-[40px] px-1 py-1.5 font-semibold">{index + 1}</td>
                        <td className="w-[280px] px-1 py-1.5"><div className="flex min-w-[240px] items-center gap-2"><span className="grid size-7 shrink-0 place-items-center rounded-md bg-blue-50 text-brand-700"><PackageIcon /></span><span className="font-medium">{line.name}</span></div></td>
                        <td className="w-[78px] px-1 py-1.5 font-mono text-[11px] text-slate-600">{line.sku}</td>
                        <td className="w-[68px] pe-3 ps-1 py-1.5"><select value={line.unit} onChange={(event) => updateLine(line.id, { unit: event.target.value })} className="h-7 rounded-md border border-slate-300 bg-white px-1 text-[11px]"><option>Pcs</option><option>Bag</option><option>Bottle</option><option>Pack</option></select></td>
                        <td className="w-[64px] px-1 py-1.5"><NumberStepper value={line.quantity} onChange={(value) => updateLine(line.id, { quantity: Math.max(1, value) })} /></td>
                        <td className="w-[52px] px-1 py-1.5"><NumberStepper value={line.freeQuantity} onChange={(value) => updateLine(line.id, { freeQuantity: Math.max(0, value) })} compact /></td>
                        <td className="w-[70px] ps-3 pe-1 py-1.5 tabular-nums">{currency(line.price)}</td>
                        <td className="w-[62px] px-1 py-1.5"><input aria-label={`${line.name} discount percent`} type="number" min="0" max="100" value={line.discount} onChange={(event) => updateLine(line.id, { discount: Number(event.target.value) })} className="h-7 w-12 rounded-md border border-slate-300 px-1 text-right text-[11px]" /></td>
                        <td className="w-[54px] px-1 py-1.5"><select value={line.vat} onChange={(event) => updateLine(line.id, { vat: Number(event.target.value) })} className="h-7 rounded-md border border-slate-300 bg-white px-1 text-[11px]"><option value={10}>10%</option><option value={5}>5%</option><option value={0}>0%</option></select></td>
                        <td className="w-[68px] px-1 py-1.5 font-semibold tabular-nums">{currency(rowTotal)}</td>
                        <td className="px-1 py-1.5"><div className="flex items-center gap-1 text-brand-700"><button aria-label={`Add note to ${line.name}`} className="rounded p-1 hover:bg-blue-50"><FileText size={13} /></button><button aria-label={`Remove ${line.name}`} onClick={() => setLines((items) => items.filter((item) => item.id !== line.id))} className="rounded p-1 text-red-600 hover:bg-red-50"><Trash2 size={13} /></button></div></td>
                      </tr>
                    })}
                    {lines.length === 0 && <tr><td colSpan={11} className="px-4 py-12 text-center text-sm text-slate-500">No items yet. Search for a product above to add it to this invoice.</td></tr>}
                  </tbody>
                </table>
              </div>
              <div className="border-t border-slate-200 px-5 py-3 text-xs text-slate-500">{lines.length} products on this invoice</div>
            </section>

            <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <label htmlFor="invoice-notes" className="mb-2 flex items-center gap-2 text-sm font-semibold"><FileText size={17} /> Notes</label>
              <textarea id="invoice-notes" value={notes} onChange={(event) => setNotes(event.target.value)} placeholder="Enter invoice notes" className="min-h-20 w-full resize-y rounded-lg border border-slate-300 p-2.5 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100" />
            </section>
          </div>

          <aside className="sticky top-4 space-y-3">
            <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
              <div className="flex items-center gap-2.5 bg-slate-100 px-3 py-2"><FileText size={15} /><h2 className="text-[13px] font-bold">Invoice Summary</h2></div>
              <div className="space-y-0 px-2.5">
                <SummaryRow label="Subtotal" value={`${currencyCode} ${currency(subtotal)}`} />
                <div className="flex items-center justify-between gap-2 border-b border-slate-200 py-1.5 text-xs"><span>Discount</span><div className="flex items-center gap-1"><input aria-label="Invoice discount" type="number" min="0" value={billDiscount} onChange={(event) => setBillDiscount(event.target.value)} className="h-7 w-14 rounded-md border border-slate-300 px-1.5 text-right" /><select value={discountType} onChange={(event) => setDiscountType(event.target.value as '%' | 'BHD')} className="h-7 rounded-md border border-slate-300 bg-white px-1.5"><option>%</option><option>BHD</option></select><b className="min-w-16 text-right tabular-nums">{currency(discountAmount)}</b></div></div>
                <div className="flex items-center justify-between gap-2 border-b border-slate-200 py-1.5 text-xs"><span>Charges</span><div className="flex items-center gap-2"><button type="button" onClick={() => setCharge((amount) => amount + 1)} className="rounded-md bg-blue-100 px-2 py-1 font-medium text-brand-700 hover:bg-blue-200"><Plus size={12} className="inline" /> Add</button><b className="min-w-16 text-right tabular-nums">{currency(charge)}</b></div></div>
                <SummaryRow label={`VAT (${lines[0]?.vat ?? 10}%)`} value={`${currencyCode} ${currency(vatAmount)}`} />
                <SummaryRow label="Round Off" value="0.000" />
                <div className="my-1 flex items-center justify-between rounded-lg bg-blue-100 px-2.5 py-1.5 text-sm font-bold text-brand-700"><span>Grand Total</span><span>{currencyCode} {currency(total)}</span></div>
              </div>
            </section>

            <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
              <div className="flex items-center gap-2.5 px-3 py-2"><CreditCard size={15} /><h2 className="text-[13px] font-bold">Payment Details</h2></div>
              <label className="mx-2.5 mb-2 flex cursor-pointer items-center gap-2 rounded-lg bg-blue-50 px-2.5 py-2 text-[11px] font-medium text-slate-700">
                <input type="checkbox" checked={creditPaymentEnabled} onChange={(event) => toggleCreditPayment(event.target.checked)} className="size-3.5 accent-blue-600" />
                Enable Credit payment for this sale
              </label>
              <div className="mx-2.5 grid grid-cols-[16px_1fr_78px] items-center gap-1.5 rounded-t-lg bg-slate-100 px-2 py-1.5 text-[10px] font-semibold text-slate-700"><span /><span>Payment Mode</span><span className="text-right">Amount</span></div>
              <div className="mx-2.5 divide-y divide-slate-200">
                {Object.entries(payments).filter(([method]) => method !== 'Credit' || creditPaymentEnabled).map(([method, payment]) => <label key={method} className="grid cursor-pointer grid-cols-[16px_1fr_78px] items-center gap-1.5 py-1 text-[11px]"><input type="checkbox" checked={payment.selected} onChange={(event) => updatePayment(method, { selected: event.target.checked })} className="size-3.5 accent-blue-600" /><span className="flex items-center gap-1"><PaymentIcon method={method} />{method}</span><input aria-label={`${method} payment amount`} type="number" min="0" step="0.001" value={payment.amount} disabled={!payment.selected} onChange={(event) => updatePayment(method, { amount: event.target.value })} className="h-7 w-full rounded-md border border-slate-300 px-1 text-right tabular-nums disabled:bg-slate-50 disabled:text-slate-400" /></label>)}
              </div>
              <div className="m-2.5 space-y-0.5 rounded-lg bg-slate-100 px-2.5 py-1.5 text-[11px]"><SummaryRow label="Collected Amount" value={`${currencyCode} ${currency(paid)}`} positive /><SummaryRow label="Balance Due" value={`${currencyCode} ${currency(balance)}`} /></div>
            </section>
          </aside>
        </div>
      </div>

      <footer className="sticky bottom-0 z-10 flex flex-wrap items-center justify-between gap-3 border-t border-slate-200 bg-white/95 px-2 py-3 backdrop-blur lg:px-4">
        <div className="flex items-center gap-3 text-sm text-slate-500"><span className="inline-flex items-center gap-2 rounded-full bg-emerald-100 px-3 py-1.5 text-xs font-semibold text-emerald-800"><span className="size-2 rounded-full bg-emerald-600" /> Online</span><span className="hidden items-center gap-1.5 sm:inline-flex"><Check size={16} className="text-emerald-700" /> All changes saved</span></div>
        <div className="flex flex-wrap justify-end gap-2"><Button size="sm" variant="outline" onClick={() => navigate('/sales/invoices')}>Cancel</Button><Button size="sm" variant="outline" onClick={saveDraft}><Database size={14} /> Save Draft</Button><Button size="sm" variant="outline" onClick={saveAndStartNewInvoice}><Plus size={14} /> Save & New</Button><Button size="sm" variant="outline" onClick={() => window.print()}><Printer size={14} /> Print</Button><Button size="sm" onClick={postInvoice}><Check size={14} /> Post Invoice</Button></div>
      </footer>
    </div>
  )
}

const selectClass = 'h-8 w-full rounded-lg border border-slate-300 bg-white px-2.5 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100'
const inputClass = 'h-8 w-full rounded-lg border border-slate-300 bg-white px-2.5 text-xs outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100'

function Field({ label, required = false, icon, children }: { label: string; required?: boolean; icon: ReactNode; children: ReactNode }) {
  return <label className="block min-w-0"><span className="mb-1 block text-[13px] font-semibold text-slate-800">{label}{required && <span className="ms-1 text-red-600">*</span>}</span><span className="relative block"><span className="pointer-events-none absolute start-3 top-1/2 z-10 -translate-y-1/2 text-slate-600">{icon}</span><span className="block [&>input]:ps-10 [&>select]:ps-10">{children}</span></span></label>
}

function Pill({ icon, children }: { icon: ReactNode; children: ReactNode }) {
  return <span className="inline-flex h-8 items-center gap-1.5 rounded-lg bg-slate-100 px-2.5 text-xs font-semibold text-slate-700">{icon}{children}</span>
}

function SummaryRow({ label, value, positive = false }: { label: string; value: string; positive?: boolean }) {
  return <div className="flex items-center justify-between gap-2 border-b border-slate-200 py-1.5 text-xs last:border-0"><span className={positive ? 'font-semibold' : ''}>{label}</span><b className={`tabular-nums ${positive ? 'text-emerald-700' : ''}`}>{value}</b></div>
}

function NumberStepper({ value, onChange, compact = false }: { value: number; onChange: (value: number) => void; compact?: boolean }) {
  return <input aria-label={compact ? 'Free quantity' : 'Quantity'} type="number" min="0" value={value} onChange={(event) => onChange(Number(event.target.value))} className={`h-7 rounded-md border border-slate-300 bg-white px-1 text-right text-[11px] outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100 ${compact ? 'w-12' : 'w-14'}`} />
}

function PaymentIcon({ method }: { method: string }) {
  const icon = method === 'Cash' ? <Banknote size={17} /> : method === 'Bank Transfer' ? <Landmark size={17} /> : method === 'Credit' ? <Database size={17} /> : <CreditCard size={17} />
  return <span className="text-slate-600">{icon}</span>
}

function PackageIcon() {
  return <Database size={17} />
}
