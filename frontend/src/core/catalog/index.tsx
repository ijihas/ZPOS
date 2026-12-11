import { useEffect, useMemo, useRef, useState, type FormEvent } from 'react'
import { useOutletContext } from 'react-router'
import { AlertTriangle, Ban, Check, CircleDollarSign, ImagePlus, Menu, Package, Pencil, Plus, Printer, Search, Trash2 } from 'lucide-react'

type Product = {
  id: number; barcode: string; code: string; name: string; arabicName: string; category: string
  brand: string; unit: string; location: string; price: number; cost: number; tax: number
  stock: number; reorder: number; description: string; active: boolean
}
type ProductForm = Omit<Product, 'id'>

const initialProducts: Product[] = [
  { id: 1, barcode: '6291000001012', code: 'MIL-001', name: 'Milk', arabicName: '', category: 'Dairy', brand: 'Fresh Farms', unit: 'Bottle', location: 'Aisle A-01', price: 1.700, cost: 1.200, tax: 10, stock: 240, reorder: 20, description: 'Full cream · 1 L', active: true },
  { id: 2, barcode: '6291000001029', code: 'RIC-002', name: 'Rice', arabicName: '', category: 'Grains', brand: 'Harvest', unit: 'Bag', location: 'Aisle B-02', price: 12.100, cost: 9.000, tax: 10, stock: 85, reorder: 15, description: 'Basmati · 5 kg', active: true },
  { id: 3, barcode: '6291000001036', code: 'SUG-003', name: 'Sugar', arabicName: '', category: 'Grocery', brand: 'Azucar', unit: 'Bag', location: 'Aisle B-04', price: 1.900, cost: 1.250, tax: 10, stock: 12, reorder: 20, description: 'White sugar · 1 kg', active: true },
  { id: 4, barcode: '6291000001043', code: 'WAT-004', name: 'Water', arabicName: '', category: 'Beverages', brand: 'Pure', unit: 'Bottle', location: 'Aisle C-01', price: 0.600, cost: 0.300, tax: 10, stock: 420, reorder: 40, description: 'Mineral water · 1.5 L', active: true },
  { id: 5, barcode: '6291000001050', code: 'SFT-005', name: 'Soft Drinks', arabicName: '', category: 'Beverages', brand: 'Cola', unit: 'Can', location: 'Aisle C-02', price: 1.000, cost: 0.650, tax: 10, stock: 156, reorder: 24, description: 'Cola · 330 ml', active: true },
  { id: 6, barcode: '6291000001067', code: 'BRD-006', name: 'Bread', arabicName: '', category: 'Bakery', brand: 'Daily Bake', unit: 'Pack', location: 'Aisle D-01', price: 1.500, cost: 0.850, tax: 10, stock: 0, reorder: 12, description: 'White sliced · 600 g', active: true },
  { id: 7, barcode: '6291000001074', code: 'EGG-007', name: 'Eggs', arabicName: '', category: 'Dairy', brand: 'Farm Fresh', unit: 'Tray', location: 'Aisle A-03', price: 4.500, cost: 3.300, tax: 10, stock: 68, reorder: 12, description: 'Farm fresh · 12 pcs', active: true },
]
const makeBlank = (): ProductForm => ({ barcode: '', code: `PRD-${String(Date.now()).slice(-6)}`, name: '', arabicName: '', category: '', brand: '', unit: '', location: '', price: 0, cost: 0, tax: 10, stock: 0, reorder: 10, description: '', active: true })
const money = (n: number) => `BHD ${n.toLocaleString('en-BH', { minimumFractionDigits: 3, maximumFractionDigits: 3 })}`
const inputClass = 'h-9 w-full rounded-lg border border-slate-200 bg-white px-2.5 text-xs text-slate-700 outline-none placeholder:text-slate-400 focus:border-blue-400 focus:ring-2 focus:ring-blue-100'

export default function CatalogPage() {
  const { sidebarVisible, setSidebarVisible } = useOutletContext<{ sidebarVisible: boolean; setSidebarVisible: React.Dispatch<React.SetStateAction<boolean>> }>()
  const [products, setProducts] = useState<Product[]>(() => { try { const stored = JSON.parse(localStorage.getItem('businesshub.products') ?? 'null'); if (Array.isArray(stored)) return stored as Product[] } catch { /* Use the starter catalog when saved data is unavailable. */ } return initialProducts })
  const [form, setForm] = useState<ProductForm>(makeBlank())
  const [editingId, setEditingId] = useState<number | null>(null)
  const [view, setView] = useState<'list' | 'form'>('list')
  const [query, setQuery] = useState('')
  const [page, setPage] = useState(1)
  const [notice, setNotice] = useState('')
  const fileInput = useRef<HTMLInputElement>(null)

  useEffect(() => { try { localStorage.setItem('businesshub.products', JSON.stringify(products)) } catch { /* Product edits remain available for this session. */ } }, [products])

  const filtered = useMemo(() => products.filter(product => `${product.name} ${product.code} ${product.barcode} ${product.category}`.toLowerCase().includes(query.toLowerCase())), [products, query])
  const pageSize = 50
  const pageCount = Math.max(1, Math.ceil(filtered.length / pageSize))
  const currentPage = Math.min(page, pageCount)
  const visibleProducts = filtered.slice((currentPage - 1) * pageSize, currentPage * pageSize)
  const lowStock = products.filter(product => product.stock > 0 && product.stock <= product.reorder).length
  const outOfStock = products.filter(product => product.stock === 0).length
  const inventoryValue = products.reduce((total, product) => total + product.stock * product.cost, 0)
  const update = (key: keyof ProductForm, value: string | number | boolean) => setForm(current => ({ ...current, [key]: value }))
  const openNew = () => { setForm(makeBlank()); setEditingId(null); setNotice(''); setView('form') }
  const edit = (product: Product) => { const { id, ...fields } = product; setForm(fields); setEditingId(id); setNotice(''); setView('form') }
  const save = (event: FormEvent, andNew = false) => {
    event.preventDefault()
    if (!form.name.trim() || !form.category || !form.unit) { setNotice('Enter a product name, category and unit.'); return }
    if (editingId !== null) setProducts(current => current.map(product => product.id === editingId ? { ...form, id: editingId } : product))
    else setProducts(current => [...current, { ...form, id: Date.now() }])
    setNotice(editingId !== null ? 'Product updated.' : 'Product saved.')
    if (andNew) { setForm(makeBlank()); setEditingId(null) }
    else setView('list')
  }
  const remove = (product: Product) => {
    setProducts(current => current.filter(item => item.id !== product.id))
    setNotice(`${product.name} deleted.`)
  }
  const exportCsv = () => {
    const rows = [['Barcode', 'Product Code', 'Product Name', 'Category', 'Selling Price (BHD)', 'Stock Qty', 'Status'], ...filtered.map(product => [product.barcode, product.code, product.name, product.category, product.price.toFixed(3), String(product.stock), product.active ? 'Active' : 'Inactive'])]
    const csv = rows.map(row => row.map(value => `"${value.replaceAll('"', '""')}"`).join(',')).join('\r\n')
    const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }))
    const anchor = document.createElement('a'); anchor.href = url; anchor.download = 'product-master.csv'; anchor.click(); URL.revokeObjectURL(url)
  }

  return <main className="min-h-full bg-[#f6f8fc] text-[#17243c]">
    <header className="flex flex-wrap items-center justify-between gap-4 border-b border-slate-200 bg-white px-5 py-4 sm:px-7">
      <div className="flex items-center gap-3"><button type="button" onClick={() => setSidebarVisible(visible => !visible)} aria-label={sidebarVisible ? 'Hide navigation menu' : 'Show navigation menu'} className="grid size-9 shrink-0 place-items-center rounded-lg border border-slate-200 text-slate-600 hover:bg-slate-50"><Menu size={17}/></button><div><h1 className="text-2xl font-bold tracking-tight sm:text-[28px]">{view === 'list' ? 'Product Master' : 'Product Creation'}</h1><p className="mt-1 text-sm text-slate-500">{view === 'list' ? 'Manage your products, pricing and stock.' : editingId ? 'Update product details.' : 'Enter the details to create a product.'}</p></div></div>
      <div className="flex flex-wrap items-center gap-2">{view === 'list' ? <><label className="flex h-9 min-w-[200px] items-center gap-2 rounded-lg bg-slate-50 px-3 text-slate-500"><Search size={16}/><input aria-label="Search products" value={query} onChange={event => { setQuery(event.target.value); setPage(1) }} placeholder="Search products..." className="w-full bg-transparent text-xs outline-none"/></label><button onClick={exportCsv} className="h-9 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50">Export</button><button onClick={() => fileInput.current?.click()} className="h-9 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50">Import Excel</button><input ref={fileInput} type="file" accept=".csv,.xls,.xlsx" className="hidden" onChange={event => { if (event.target.files?.length) setNotice(`${event.target.files[0].name} selected. Import processing is not connected yet.`); event.target.value = '' }}/><button type="button" onClick={() => window.print()} className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50"><Printer size={15}/>Print</button><button onClick={openNew} className="inline-flex h-9 items-center gap-1.5 rounded-lg bg-blue-600 px-3 text-xs font-semibold text-white hover:bg-blue-700"><Plus size={16}/>Add New Product</button></> : <button onClick={() => setView('list')} className="h-9 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50">Back to products</button>}</div>
    </header>

    <div className="mx-auto max-w-[1600px] space-y-5 p-4 sm:p-6 2xl:p-7">
      {view === 'list' ? <>
        <section className="w-full overflow-x-auto" style={{ display: 'grid', gridTemplateColumns: 'repeat(4, minmax(0, 1fr))', gap: '8px' }}>
          <Metric label="Total Products" value={products.length.toLocaleString()} note="In product catalog" icon={<Package size={19}/>} tone="blue"/>
          <Metric label="Low Stock Items" value={lowStock} note="Below reorder level" icon={<AlertTriangle size={19}/>} tone="amber"/>
          <Metric label="Out of Stock Items" value={outOfStock} note="Restock required" icon={<Ban size={19}/>} tone="rose"/>
          <Metric label="Inventory Value" value={money(inventoryValue)} note="At cost across products" icon={<CircleDollarSign size={19}/>} tone="green"/>
        </section>
        <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
          <div className="flex items-center justify-between border-b border-slate-100 px-4 py-4 sm:px-5"><div><h2 className="text-lg font-semibold">Product List</h2><p className="mt-0.5 text-xs text-slate-500">{filtered.length} products</p></div><button onClick={openNew} className="inline-flex h-9 items-center gap-1.5 rounded-lg bg-blue-600 px-3 text-xs font-semibold text-white hover:bg-blue-700"><Plus size={16}/>Add New Product</button></div>
          <div className="overflow-x-auto"><table className="w-full min-w-[800px] text-left"><thead className="bg-slate-50 text-[11px] font-medium text-slate-500"><tr>{['Barcode', 'Product Code', 'Product Name', 'Category', 'Selling Price', 'Stock Qty', 'Status', 'Actions'].map(item => <th key={item} className="whitespace-nowrap px-4 py-3">{item}</th>)}</tr></thead><tbody className="divide-y divide-slate-100">{visibleProducts.map(product => <tr key={product.id} className="hover:bg-slate-50/70"><td className="px-4 py-3 text-xs text-slate-500">{product.barcode || '—'}</td><td className="px-4 py-3 text-xs text-slate-600">{product.code}</td><td className="px-4 py-3"><span className="block text-sm font-semibold">{product.name}</span><span className="mt-0.5 block text-[11px] text-slate-400">{product.description}</span></td><td className="px-4 py-3 text-xs text-slate-500">{product.category}</td><td className="whitespace-nowrap px-4 py-3 text-sm font-medium">{money(product.price)}</td><td className={`px-4 py-3 text-sm font-medium ${product.stock === 0 ? 'text-rose-600' : product.stock <= product.reorder ? 'text-amber-600' : 'text-slate-600'}`}>{product.stock}</td><td className="px-4 py-3"><span className={`rounded-md px-2 py-1 text-[10px] font-medium ${product.stock === 0 ? 'bg-rose-50 text-rose-600' : product.stock <= product.reorder ? 'bg-amber-50 text-amber-700' : 'bg-emerald-50 text-emerald-700'}`}>{product.stock === 0 ? 'Out of stock' : product.stock <= product.reorder ? 'Low stock' : product.active ? 'Active' : 'Inactive'}</span></td><td className="px-4 py-3"><div className="flex items-center gap-1"><button type="button" title="Edit product" onClick={() => edit(product)} aria-label={`Edit ${product.name}`} className="grid size-7 place-items-center rounded-md bg-blue-50 text-brand-700 hover:bg-blue-100"><Pencil size={14}/></button><button type="button" title="Delete product" onClick={() => remove(product)} aria-label={`Delete ${product.name}`} className="grid size-7 place-items-center rounded-md bg-red-50 text-red-700 hover:bg-red-100"><Trash2 size={14}/></button></div></td></tr>)}{filtered.length === 0 && <tr><td colSpan={8} className="px-4 py-12 text-center text-sm text-slate-500">No products match your search.</td></tr>}</tbody></table></div>
          <footer className="flex flex-wrap items-center justify-between gap-3 border-t border-slate-100 px-4 py-3 text-xs text-slate-500"><span>Showing {filtered.length ? (currentPage - 1) * pageSize + 1 : 0}–{Math.min(currentPage * pageSize, filtered.length)} of {filtered.length} products <span className="text-slate-400">· 50 per page</span></span>{pageCount > 1 && <div className="flex items-center gap-2"><button type="button" disabled={currentPage === 1} onClick={() => setPage(currentPage - 1)} className="rounded-md border border-slate-200 px-2.5 py-1.5 disabled:opacity-40">Previous</button><span>Page {currentPage} of {pageCount}</span><button type="button" disabled={currentPage === pageCount} onClick={() => setPage(currentPage + 1)} className="rounded-md border border-slate-200 px-2.5 py-1.5 disabled:opacity-40">Next</button></div>}</footer>
        </section>
        {notice && <p role="status" className="text-xs text-slate-500">{notice}</p>}
      </> : <form onSubmit={event => save(event)} className="mx-auto max-w-5xl rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:p-6">
        <div className="mb-4 flex items-center justify-between"><div><h2 className="text-lg font-semibold">{editingId ? 'Edit product' : 'Add new product'}</h2><p className="mt-0.5 text-xs text-slate-500">Enter the product details below.</p></div><span className="rounded-lg bg-blue-50 px-2.5 py-1 text-xs font-medium text-blue-600">{editingId ? 'Editing' : 'New'}</span></div>
        <button type="button" onClick={() => setNotice('Image upload is ready to connect.')} className="mb-4 flex h-[72px] w-full items-center gap-3 rounded-xl border border-dashed border-blue-200 bg-slate-50 px-4 text-left hover:bg-blue-50/50"><ImagePlus size={23} className="text-blue-600"/><span><span className="block text-sm font-medium text-blue-600">Upload product image</span><span className="mt-0.5 block text-xs text-slate-500">PNG or JPG · Max 5 MB</span></span></button>
        <div className="grid grid-cols-2 gap-x-3 gap-y-3 sm:grid-cols-3">
          <Field label="Barcode"><input value={form.barcode} onChange={event => update('barcode', event.target.value)} placeholder="Enter barcode" className={inputClass}/></Field>
          <Field label="Product Code"><input value={form.code} onChange={event => update('code', event.target.value)} className={inputClass}/></Field>
          <Field label="Product Name *"><input required value={form.name} onChange={event => update('name', event.target.value)} placeholder="Enter product name" className={inputClass}/></Field>
          <Field label="Arabic Name"><input dir="auto" value={form.arabicName} onChange={event => update('arabicName', event.target.value)} placeholder="أدخل اسم المنتج" className={inputClass}/></Field>
          <Field label="Category *"><select required value={form.category} onChange={event => update('category', event.target.value)} className={inputClass}><option value="">Select category</option>{['Dairy', 'Grains', 'Grocery', 'Beverages', 'Bakery', 'Produce', 'Frozen'].map(value => <option key={value}>{value}</option>)}</select></Field>
          <Field label="Brand"><input value={form.brand} onChange={event => update('brand', event.target.value)} placeholder="Select brand" className={inputClass}/></Field>
          <Field label="Unit *"><select required value={form.unit} onChange={event => update('unit', event.target.value)} className={inputClass}><option value="">Select unit</option>{['Pcs', 'Bottle', 'Bag', 'Pack', 'Can', 'Tray', 'Kg', 'Box'].map(value => <option key={value}>{value}</option>)}</select></Field>
          <Field label="Location"><input value={form.location} onChange={event => update('location', event.target.value)} placeholder="e.g. Aisle A-01" className={inputClass}/></Field>
          <Field label="Selling Price *"><MoneyInput value={form.price} onChange={value => update('price', value)}/></Field>
          <Field label="Cost Price"><MoneyInput value={form.cost} onChange={value => update('cost', value)}/></Field>
          <Field label="Tax %"><input type="number" min="0" value={form.tax} onChange={event => update('tax', Number(event.target.value))} className={inputClass}/></Field>
          <Field label="Opening Stock"><input type="number" min="0" value={form.stock} onChange={event => update('stock', Number(event.target.value))} className={inputClass}/></Field>
          <Field label="Reorder Level"><input type="number" min="0" value={form.reorder} onChange={event => update('reorder', Number(event.target.value))} className={inputClass}/></Field>
          <Field label="Description" wide><textarea rows={3} value={form.description} onChange={event => update('description', event.target.value)} placeholder="Add a short product description..." className={`${inputClass} min-h-[78px] resize-y py-2`}/></Field>
        </div>
        <div className="mt-4 flex items-center justify-between border-b border-slate-100 pb-3"><label className="flex cursor-pointer items-center gap-2 text-sm font-medium"><input type="checkbox" checked={form.active} onChange={event => update('active', event.target.checked)} className="size-4 accent-emerald-500"/>Active Status</label><span className="text-xs text-slate-400">Available for sale</span></div>
        <div className="mt-3 flex flex-wrap gap-2"><button className="inline-flex h-9 items-center justify-center gap-1.5 rounded-lg bg-blue-600 px-3 text-xs font-semibold text-white hover:bg-blue-700"><Check size={15}/>Save</button><button type="button" onClick={event => save(event, true)} className="inline-flex h-9 items-center justify-center gap-1 rounded-lg bg-blue-50 px-3 text-xs font-medium text-blue-600 hover:bg-blue-100"><Plus size={15}/>Save & New</button><button type="button" onClick={() => { setForm(makeBlank()); setEditingId(null); setNotice('') }} className="h-9 rounded-lg border border-slate-200 px-3 text-xs text-slate-600 hover:bg-slate-50">Clear</button></div>
        {notice && <p role="status" className="mt-3 text-xs text-slate-500">{notice}</p>}
      </form>}
    </div>
  </main>
}

function Field({ label, wide, children }: { label: string; wide?: boolean; children: React.ReactNode }) {
  return <label className={`block min-w-0 text-xs font-medium text-slate-600 ${wide ? 'sm:col-span-2' : ''}`}>{label}<span className="mt-1 block">{children}</span></label>
}
function MoneyInput({ value, onChange }: { value: number; onChange: (value: number) => void }) {
  return <span className="relative block"><span className="absolute left-2.5 top-1/2 -translate-y-1/2 text-[10px] text-slate-400">BHD</span><input type="number" min="0" step="0.001" value={value} onChange={event => onChange(Number(event.target.value))} className={`${inputClass} pl-10`}/></span>
}
function Metric({ label, value, note, icon, tone }: { label: string; value: string | number; note: string; icon: React.ReactNode; tone: 'blue' | 'amber' | 'rose' | 'green' }) {
  const colors = { blue: 'text-blue-600', amber: 'text-amber-600', rose: 'text-rose-600', green: 'text-emerald-600' }
  return <article className="min-w-0 flex-1 rounded-xl border border-slate-200 bg-white px-2 py-2 shadow-sm sm:px-3"><div className="flex items-center justify-between gap-1"><span className="truncate text-[10px] text-slate-500">{label}</span><span className={`shrink-0 [&>svg]:size-4 ${colors[tone]}`}>{icon}</span></div><p className="mt-1 truncate text-base font-bold tracking-tight sm:text-lg">{value}</p><p className={`mt-0.5 truncate text-[9px] ${colors[tone]}`}>{note}</p></article>
}
