// Product Master (designer's screen) on /api/inventory/items: summary cards, the paged product list and the product
// form (barcode, code, names, category, brand, unit, location, prices, tax, opening stock, reorder level, image).
import { useEffect, useRef, useState, type FormEvent } from 'react'
import { useOutletContext } from 'react-router'
import { AlertTriangle, Ban, Check, CircleDollarSign, ImagePlus, Menu, Package, Pencil, Plus, Printer, Search, Trash2 } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useMoney } from '@/core/dashboard/hooks/useDashboard'
import { isApiError } from '@/shared/api/client'
import { downloadBlob, parseCsv, toCsv } from '@/shared/utils/csv'
import {
  PAGE_SIZE,
  getAllProducts,
  getProduct,
  useDeleteProduct,
  useImportProducts,
  usePickers,
  useProductPage,
  useSaveProduct,
  type ImportRow,
  type Product,
  type ProductListItem,
  type SaveProduct,
} from './api'

type ProductForm = {
  barcode: string; code: string; name: string; arabicName: string; categoryId: string; brand: string; unit: string; location: string
  price: number; cost: number; tax: number | ''; stock: number; reorder: number; description: string; active: boolean
}

const makeBlank = (tax: number | ''): ProductForm => ({ barcode: '', code: '', name: '', arabicName: '', categoryId: '', brand: '', unit: '', location: '', price: 0, cost: 0, tax, stock: 0, reorder: 10, description: '', active: true })
const inputClass = 'h-9 w-full rounded-lg border border-slate-200 bg-white px-2.5 text-xs text-slate-700 outline-none placeholder:text-slate-400 focus:border-blue-400 focus:ring-2 focus:ring-blue-100'
const csvKeys = ['barcode', 'code', 'name', 'category', 'brand', 'unit', 'price', 'cost', 'tax', 'stock', 'reorder', 'location', 'status'] as const

export default function CatalogPage() {
  const { t } = useTranslation('catalog')
  const money = useMoney()
  const { sidebarVisible, setSidebarVisible } = useOutletContext<{ sidebarVisible: boolean; setSidebarVisible: React.Dispatch<React.SetStateAction<boolean>> }>()
  const pickers = usePickers()
  const defaultTax = pickers.tax.data && pickers.tax.data.taxMode !== 'None' ? pickers.tax.data.defaultTaxRate : ''
  const [form, setForm] = useState<ProductForm>(() => makeBlank(''))
  const [editing, setEditing] = useState<Product | null>(null)
  const [view, setView] = useState<'list' | 'form'>('list')
  const [queryDraft, setQueryDraft] = useState('')
  const [query, setQuery] = useState('')
  const [page, setPage] = useState(1)
  const [notice, setNotice] = useState('')
  const [image, setImage] = useState<{ file: File; preview: string } | null>(null)
  const fileInput = useRef<HTMLInputElement>(null)
  const imageInput = useRef<HTMLInputElement>(null)
  const list = useProductPage(query, page)
  const save = useSaveProduct()
  const remove = useDeleteProduct()
  const importer = useImportProducts()

  // Search as you type (one request after a short pause).
  useEffect(() => {
    const timer = setTimeout(() => { setQuery(queryDraft.trim()); setPage(1) }, 300)
    return () => clearTimeout(timer)
  }, [queryDraft])

  // The chosen image's preview URL is released when replaced or cleared.
  useEffect(() => () => { if (image) URL.revokeObjectURL(image.preview) }, [image])

  const products = list.data?.items ?? []
  const total = list.data?.total ?? 0
  const summary = list.data?.summary
  const pageCount = Math.max(1, Math.ceil(total / PAGE_SIZE))
  const currentPage = Math.min(page, pageCount)
  const categories = pickers.categories.data ?? []
  const units = pickers.units.data ?? []
  const unitLabel = (code: string) => t(`units.${code}`, { defaultValue: code })
  const errorText = (error: unknown) => (isApiError(error) ? (error.problem.title ?? t('messages.failed')) : t('messages.failed'))
  const update = (key: keyof ProductForm, value: string | number | boolean) => setForm(current => ({ ...current, [key]: value }))

  const openNew = () => { setForm(makeBlank(defaultTax)); setEditing(null); setImage(null); setNotice(''); setView('form') }
  const edit = async (row: ProductListItem) => {
    setNotice('')
    try {
      const p = await getProduct(row.id)
      setForm({
        barcode: p.barcodes.find(b => !b.unit || b.unit === p.baseUnit)?.barcode ?? p.barcodes[0]?.barcode ?? '', code: p.code, name: p.name,
        arabicName: p.nameAr ?? '', categoryId: p.categoryId ?? '', brand: p.brandName ?? '', unit: p.baseUnit, location: p.location ?? '',
        price: p.sellingPrice, cost: p.purchasePrice, tax: p.taxRate ?? '', stock: p.totalQuantity, reorder: p.reorderLevel, description: p.description ?? '', active: p.isActive,
      })
      setEditing(p); setImage(null); setView('form')
    } catch (error) { setNotice(errorText(error)) }
  }

  const submit = (event: FormEvent, andNew = false) => {
    event.preventDefault()
    if (!form.name.trim() || !form.unit) { setNotice(t('messages.required')); return }
    const keep = editing
    // The form edits the base unit's barcode; other barcodes and alternate units are kept as they are.
    const otherBarcodes = (keep?.barcodes ?? []).filter(b => b.unit && b.unit !== keep?.baseUnit)
    const body: SaveProduct = {
      name: form.name.trim(), code: form.code.trim() || undefined, nameAr: form.arabicName.trim() || undefined, type: keep?.type ?? 'Stock',
      categoryId: form.categoryId || null, brandId: null, baseUnit: form.unit, purchasePrice: form.cost, sellingPrice: form.price,
      taxRate: form.tax === '' ? null : Number(form.tax), hsnSac: keep?.hsnSac, reorderLevel: form.reorder, location: form.location.trim() || undefined,
      description: form.description.trim() || undefined, isActive: form.active,
      barcodes: [...(form.barcode.trim() ? [{ barcode: form.barcode.trim(), unit: null }] : []), ...otherBarcodes],
      units: keep?.units ?? [],
      openingStock: !keep && form.stock > 0 ? { quantity: form.stock, unitCost: form.cost } : null,
    }
    save.mutate({ id: keep?.id ?? null, body, brandName: form.brand.trim(), image: image?.file ?? null }, {
      onSuccess: (saved) => {
        setNotice(keep ? t('messages.updated', { name: saved.name }) : t('messages.saved', { name: saved.name }))
        if (andNew) { setForm(makeBlank(defaultTax)); setEditing(null); setImage(null) }
        else setView('list')
      },
      onError: (error) => setNotice(isApiError(error) && error.problem.errors ? Object.values(error.problem.errors)[0][0] : errorText(error)),
    })
  }

  const removeProduct = (product: ProductListItem) => {
    if (!window.confirm(t('messages.confirmDelete', { name: product.name }))) return
    remove.mutate(product.id, { onSuccess: () => setNotice(t('messages.deleted', { name: product.name })), onError: (error) => setNotice(errorText(error)) })
  }

  const statusOf = (p: ProductListItem) => (p.stockState === 'Out' ? 'out' : p.stockState === 'Low' ? 'low' : p.isActive ? 'active' : 'inactive')

  const exportCsv = async () => {
    try {
      const all = await getAllProducts(query)
      const rows = [csvKeys.map(k => t(`csv.${k}`)), ...all.map(p => [p.barcode ?? '', p.code, p.name, p.categoryName ?? '', '', p.baseUnit, p.sellingPrice.toFixed(money.digits),
        p.purchasePrice.toFixed(money.digits), '', String(p.quantity), String(p.reorderLevel), '', t(`status.${statusOf(p)}`)])]
      downloadBlob(toCsv(rows), 'product-master.csv')
    } catch (error) { setNotice(errorText(error)) }
  }

  /** CSV with a header row (the export's columns in English or Arabic). Stock is opening stock, at the cost price. */
  const importCsv = async (file: File) => {
    if (!file.name.toLowerCase().endsWith('.csv')) { setNotice(t('messages.csvOnly')); return }
    const rows = parseCsv(await file.text())
    if (rows.length < 2) { setNotice(t('messages.importEmpty')); return }
    const header = rows[0].map(h => h.trim().toLowerCase())
    const col = (key: string) => header.findIndex(h => [key, t(`csv.${key}`, { lng: 'en' }).toLowerCase(), t(`csv.${key}`, { lng: 'ar' }).toLowerCase()].includes(h))
    const at = (row: string[], key: string) => { const i = col(key); return i >= 0 ? (row[i] ?? '').trim() : '' }
    const num = (value: string) => (value === '' ? 0 : Number(value) || 0)
    const inactive = [t('status.inactive', { lng: 'en' }).toLowerCase(), t('status.inactive', { lng: 'ar' })]
    const body: ImportRow[] = rows.slice(1).map(row => ({
      name: at(row, 'name'), code: at(row, 'code') || undefined, barcode: at(row, 'barcode') || undefined, categoryName: at(row, 'category') || undefined,
      brandName: at(row, 'brand') || undefined, unit: at(row, 'unit') || undefined, sellingPrice: num(at(row, 'price')), purchasePrice: num(at(row, 'cost')),
      taxRate: at(row, 'tax') === '' ? null : num(at(row, 'tax')), reorderLevel: num(at(row, 'reorder')), openingStock: num(at(row, 'stock')),
      location: at(row, 'location') || undefined, isActive: !inactive.includes(at(row, 'status').toLowerCase()),
    }))
    importer.mutate(body, {
      onSuccess: (result) => setNotice(result.errors.length === 0
        ? t('messages.imported', { count: result.created })
        : t('messages.importedWithErrors', {
          count: result.created,
          failed: new Set(result.errors.map(e => e.row)).size,
          // +1: the file's first line is the header.
          first: `${t('messages.row', { row: result.errors[0].row + 1 })}: ${result.errors[0].message}`,
        })),
      onError: (error) => setNotice(errorText(error)),
    })
  }

  const chooseImage = (file: File | undefined) => {
    if (!file) return
    if (!['image/png', 'image/jpeg', 'image/webp'].includes(file.type) || file.size > 2 * 1024 * 1024) { setNotice(t('messages.imageRules')); return }
    setImage({ file, preview: URL.createObjectURL(file) })
  }
  const shownImage = image?.preview ?? editing?.imageUrl ?? null

  return <main className="min-h-full bg-[#f6f8fc] text-[#17243c]">
    <header className="flex flex-wrap items-center justify-between gap-4 border-b border-slate-200 bg-white px-5 py-4 sm:px-7">
      <div className="flex items-center gap-3"><button type="button" onClick={() => setSidebarVisible(visible => !visible)} aria-label={sidebarVisible ? t('hideMenu') : t('showMenu')} className="grid size-9 shrink-0 place-items-center rounded-lg border border-slate-200 text-slate-600 hover:bg-slate-50"><Menu size={17}/></button><div><h1 className="text-2xl font-bold tracking-tight sm:text-[28px]">{view === 'list' ? t('title') : t('createTitle')}</h1><p className="mt-1 text-sm text-slate-500">{view === 'list' ? t('subtitle') : editing ? t('editSubtitle') : t('createSubtitle')}</p></div></div>
      <div className="flex flex-wrap items-center gap-2">{view === 'list' ? <><label className="flex h-9 min-w-[200px] items-center gap-2 rounded-lg bg-slate-50 px-3 text-slate-500"><Search size={16}/><input aria-label={t('search')} value={queryDraft} onChange={event => setQueryDraft(event.target.value)} placeholder={t('searchPlaceholder')} className="w-full bg-transparent text-xs outline-none"/></label><button onClick={() => void exportCsv()} className="h-9 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50">{t('export')}</button><button onClick={() => fileInput.current?.click()} disabled={importer.isPending} className="h-9 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50">{importer.isPending ? t('importing') : t('import')}</button><input ref={fileInput} type="file" accept=".csv" className="hidden" onChange={event => { const file = event.target.files?.[0]; if (file) void importCsv(file); event.target.value = '' }}/><button type="button" onClick={() => window.print()} className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50"><Printer size={15}/>{t('print')}</button><button onClick={openNew} className="inline-flex h-9 items-center gap-1.5 rounded-lg bg-blue-600 px-3 text-xs font-semibold text-white hover:bg-blue-700"><Plus size={16}/>{t('add')}</button></> : <button onClick={() => setView('list')} className="h-9 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50">{t('back')}</button>}</div>
    </header>

    <div className="mx-auto max-w-[1600px] space-y-5 p-4 sm:p-6 2xl:p-7">
      {view === 'list' ? <>
        <section className="w-full overflow-x-auto" style={{ display: 'grid', gridTemplateColumns: 'repeat(4, minmax(0, 1fr))', gap: '8px' }}>
          <Metric label={t('metrics.total')} value={summary ? summary.totalItems.toLocaleString() : '—'} note={t('metrics.totalNote')} icon={<Package size={19}/>} tone="blue"/>
          <Metric label={t('metrics.low')} value={summary?.lowStock ?? '—'} note={t('metrics.lowNote')} icon={<AlertTriangle size={19}/>} tone="amber"/>
          <Metric label={t('metrics.out')} value={summary?.outOfStock ?? '—'} note={t('metrics.outNote')} icon={<Ban size={19}/>} tone="rose"/>
          <Metric label={t('metrics.value')} value={summary ? money.format(summary.inventoryValue) : '—'} note={t('metrics.valueNote')} icon={<CircleDollarSign size={19}/>} tone="green"/>
        </section>
        <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
          <div className="flex items-center justify-between border-b border-slate-100 px-4 py-4 sm:px-5"><div><h2 className="text-lg font-semibold">{t('list.title')}</h2><p className="mt-0.5 text-xs text-slate-500">{t('list.count', { count: total })}</p></div><button onClick={openNew} className="inline-flex h-9 items-center gap-1.5 rounded-lg bg-blue-600 px-3 text-xs font-semibold text-white hover:bg-blue-700"><Plus size={16}/>{t('add')}</button></div>
          <div className="overflow-x-auto"><table className="w-full min-w-[800px] text-start"><thead className="bg-slate-50 text-[11px] font-medium text-slate-500"><tr>{['barcode', 'code', 'name', 'category', 'price', 'stock', 'status', 'actions'].map(item => <th key={item} className="whitespace-nowrap px-4 py-3 text-start">{t(`columns.${item}`)}</th>)}</tr></thead><tbody className="divide-y divide-slate-100">{products.map(product => { const state = statusOf(product); return <tr key={product.id} className="hover:bg-slate-50/70"><td className="px-4 py-3 text-xs text-slate-500" dir="ltr">{product.barcode || '—'}</td><td className="px-4 py-3 text-xs text-slate-600" dir="ltr">{product.code}</td><td className="px-4 py-3"><span className="block text-sm font-semibold">{product.name}</span><span className="mt-0.5 block text-[11px] text-slate-400">{product.nameAr}</span></td><td className="px-4 py-3 text-xs text-slate-500">{product.categoryName ?? '—'}</td><td className="whitespace-nowrap px-4 py-3 text-sm font-medium">{money.format(product.sellingPrice)}</td><td className={`px-4 py-3 text-sm font-medium ${state === 'out' ? 'text-rose-600' : state === 'low' ? 'text-amber-600' : 'text-slate-600'}`}>{product.quantity.toLocaleString()} <span className="text-[10px] font-normal text-slate-400">{unitLabel(product.baseUnit)}</span></td><td className="px-4 py-3"><span className={`rounded-md px-2 py-1 text-[10px] font-medium ${state === 'out' ? 'bg-rose-50 text-rose-600' : state === 'low' ? 'bg-amber-50 text-amber-700' : state === 'active' ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-500'}`}>{t(`status.${state}`)}</span></td><td className="px-4 py-3"><div className="flex items-center gap-1"><button type="button" title={t('list.edit')} onClick={() => void edit(product)} aria-label={t('list.editNamed', { name: product.name })} className="grid size-7 place-items-center rounded-md bg-blue-50 text-brand-700 hover:bg-blue-100"><Pencil size={14}/></button><button type="button" title={t('list.delete')} onClick={() => removeProduct(product)} aria-label={t('list.deleteNamed', { name: product.name })} className="grid size-7 place-items-center rounded-md bg-red-50 text-red-700 hover:bg-red-100"><Trash2 size={14}/></button></div></td></tr> })}{list.isPending && <tr><td colSpan={8} className="px-4 py-12 text-center text-sm text-slate-500">{t('list.loading')}</td></tr>}{list.isError && <tr><td colSpan={8} className="px-4 py-12 text-center text-sm text-red-600">{errorText(list.error)}</td></tr>}{list.isSuccess && products.length === 0 && <tr><td colSpan={8} className="px-4 py-12 text-center text-sm text-slate-500">{query ? t('list.noMatches') : t('list.empty')}</td></tr>}</tbody></table></div>
          <footer className="flex flex-wrap items-center justify-between gap-3 border-t border-slate-100 px-4 py-3 text-xs text-slate-500"><span>{t('list.showing', { from: total ? (currentPage - 1) * PAGE_SIZE + 1 : 0, to: Math.min(currentPage * PAGE_SIZE, total), total })} <span className="text-slate-400">· {t('list.perPage', { count: PAGE_SIZE })}</span></span>{pageCount > 1 && <div className="flex items-center gap-2"><button type="button" disabled={currentPage === 1} onClick={() => setPage(currentPage - 1)} className="rounded-md border border-slate-200 px-2.5 py-1.5 disabled:opacity-40">{t('list.previous')}</button><span>{t('list.pageOf', { page: currentPage, pages: pageCount })}</span><button type="button" disabled={currentPage === pageCount} onClick={() => setPage(currentPage + 1)} className="rounded-md border border-slate-200 px-2.5 py-1.5 disabled:opacity-40">{t('list.next')}</button></div>}</footer>
        </section>
        {notice && <p role="status" className="text-xs text-slate-500">{notice}</p>}
      </> : <form onSubmit={event => submit(event)} className="mx-auto max-w-5xl rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:p-6">
        <div className="mb-4 flex items-center justify-between"><div><h2 className="text-lg font-semibold">{editing ? t('form.editTitle') : t('form.newTitle')}</h2><p className="mt-0.5 text-xs text-slate-500">{t('form.hint')}</p></div><span className="rounded-lg bg-blue-50 px-2.5 py-1 text-xs font-medium text-blue-600">{editing ? t('form.editing') : t('form.new')}</span></div>
        <button type="button" onClick={() => imageInput.current?.click()} className="mb-4 flex h-[72px] w-full items-center gap-3 rounded-xl border border-dashed border-blue-200 bg-slate-50 px-4 text-start hover:bg-blue-50/50">{shownImage ? <img src={shownImage} alt="" className="size-12 rounded-lg object-cover"/> : <ImagePlus size={23} className="text-blue-600"/>}<span><span className="block text-sm font-medium text-blue-600">{shownImage ? t('form.changeImage') : t('form.uploadImage')}</span><span className="mt-0.5 block text-xs text-slate-500">{t('form.imageHint')}</span></span></button>
        <input ref={imageInput} type="file" accept="image/png,image/jpeg,image/webp" className="hidden" onChange={event => { chooseImage(event.target.files?.[0]); event.target.value = '' }}/>
        <div className="grid grid-cols-2 gap-x-3 gap-y-3 sm:grid-cols-3">
          <Field label={t('fields.barcode')}><input dir="ltr" value={form.barcode} onChange={event => update('barcode', event.target.value)} placeholder={t('fields.barcodePlaceholder')} className={inputClass}/></Field>
          <Field label={t('fields.code')}><input dir="ltr" value={form.code} onChange={event => update('code', event.target.value)} placeholder={t('fields.codeAuto')} className={inputClass}/></Field>
          <Field label={`${t('fields.name')} *`}><input required value={form.name} onChange={event => update('name', event.target.value)} placeholder={t('fields.namePlaceholder')} className={inputClass}/></Field>
          <Field label={t('fields.arabicName')}><input dir="auto" value={form.arabicName} onChange={event => update('arabicName', event.target.value)} placeholder="أدخل اسم المنتج" className={inputClass}/></Field>
          <Field label={t('fields.category')}><select value={form.categoryId} onChange={event => update('categoryId', event.target.value)} className={inputClass}><option value="">{t('fields.categoryPlaceholder')}</option>{categories.filter(c => c.isActive || c.id === form.categoryId).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}</select></Field>
          <Field label={t('fields.brand')}><input list="product-brands" value={form.brand} onChange={event => update('brand', event.target.value)} placeholder={t('fields.brandPlaceholder')} className={inputClass}/><datalist id="product-brands">{pickers.brands.data?.map(b => <option key={b.id} value={b.name}/>)}</datalist></Field>
          <Field label={`${t('fields.unit')} *`}><select required value={form.unit} onChange={event => update('unit', event.target.value)} className={inputClass}><option value="">{t('fields.unitPlaceholder')}</option>{units.map(code => <option key={code} value={code}>{unitLabel(code)}</option>)}</select></Field>
          <Field label={t('fields.location')}><input value={form.location} onChange={event => update('location', event.target.value)} placeholder={t('fields.locationPlaceholder')} className={inputClass}/></Field>
          <Field label={`${t('fields.price')} *`}><MoneyInput currency={money.currency} step={money.step} value={form.price} onChange={value => update('price', value)}/></Field>
          <Field label={t('fields.cost')}><MoneyInput currency={money.currency} step={money.step} value={form.cost} onChange={value => update('cost', value)}/></Field>
          <Field label={t('fields.tax')}><input type="number" min="0" max="100" step="any" dir="ltr" value={form.tax} placeholder={t('fields.taxDefault')} onChange={event => update('tax', event.target.value === '' ? '' : Number(event.target.value))} className={inputClass}/></Field>
          <Field label={t('fields.stock')}><input type="number" min="0" step="any" dir="ltr" disabled={!!editing} value={form.stock} onChange={event => update('stock', Number(event.target.value))} className={`${inputClass} disabled:bg-slate-50 disabled:text-slate-400`}/>{editing && <span className="mt-1 block text-[10px] font-normal text-slate-400">{t('fields.stockHint')}</span>}</Field>
          <Field label={t('fields.reorder')}><input type="number" min="0" step="any" dir="ltr" value={form.reorder} onChange={event => update('reorder', Number(event.target.value))} className={inputClass}/></Field>
          <Field label={t('fields.description')} wide><textarea rows={3} value={form.description} onChange={event => update('description', event.target.value)} placeholder={t('fields.descriptionPlaceholder')} className={`${inputClass} min-h-[78px] resize-y py-2`}/></Field>
        </div>
        <div className="mt-4 flex items-center justify-between border-b border-slate-100 pb-3"><label className="flex cursor-pointer items-center gap-2 text-sm font-medium"><input type="checkbox" checked={form.active} onChange={event => update('active', event.target.checked)} className="size-4 accent-emerald-500"/>{t('form.activeStatus')}</label><span className="text-xs text-slate-400">{t('form.availableForSale')}</span></div>
        <div className="mt-3 flex flex-wrap gap-2"><button disabled={save.isPending} className="inline-flex h-9 items-center justify-center gap-1.5 rounded-lg bg-blue-600 px-3 text-xs font-semibold text-white hover:bg-blue-700"><Check size={15}/>{save.isPending ? t('form.saving') : t('form.save')}</button><button type="button" disabled={save.isPending} onClick={event => submit(event, true)} className="inline-flex h-9 items-center justify-center gap-1 rounded-lg bg-blue-50 px-3 text-xs font-medium text-blue-600 hover:bg-blue-100"><Plus size={15}/>{t('form.saveNew')}</button><button type="button" onClick={() => { setForm(makeBlank(defaultTax)); setEditing(null); setImage(null); setNotice('') }} className="h-9 rounded-lg border border-slate-200 px-3 text-xs text-slate-600 hover:bg-slate-50">{t('form.clear')}</button></div>
        {notice && <p role="status" className="mt-3 text-xs text-slate-500">{notice}</p>}
      </form>}
    </div>
  </main>
}

function Field({ label, wide, children }: { label: string; wide?: boolean; children: React.ReactNode }) {
  return <label className={`block min-w-0 text-xs font-medium text-slate-600 ${wide ? 'sm:col-span-2' : ''}`}>{label}<span className="mt-1 block">{children}</span></label>
}
function MoneyInput({ value, currency, step, onChange }: { value: number; currency: string; step: number; onChange: (value: number) => void }) {
  return <span className="relative block"><span className="absolute start-2.5 top-1/2 -translate-y-1/2 text-[10px] text-slate-400">{currency}</span><input type="number" min="0" step={step} dir="ltr" value={value} onChange={event => onChange(Number(event.target.value))} className={`${inputClass} ps-10`}/></span>
}
function Metric({ label, value, note, icon, tone }: { label: string; value: string | number; note: string; icon: React.ReactNode; tone: 'blue' | 'amber' | 'rose' | 'green' }) {
  const colors = { blue: 'text-blue-600', amber: 'text-amber-600', rose: 'text-rose-600', green: 'text-emerald-600' }
  return <article className="min-w-0 flex-1 rounded-xl border border-slate-200 bg-white px-2 py-2 shadow-sm sm:px-3"><div className="flex items-center justify-between gap-1"><span className="truncate text-[10px] text-slate-500">{label}</span><span className={`shrink-0 [&>svg]:size-4 ${colors[tone]}`}>{icon}</span></div><p className="mt-1 truncate text-base font-bold tracking-tight sm:text-lg">{value}</p><p className={`mt-0.5 truncate text-[9px] ${colors[tone]}`}>{note}</p></article>
}
