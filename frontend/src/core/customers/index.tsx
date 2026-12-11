// Customer Master (designer's screen): summary cards, quick actions, the paged list (search, type tabs) and the
// customer form (four tabs), all on the server: /api/customers (+ /summary, /import, /{id}/credit-limit).
import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Check, ChevronDown, CircleDollarSign, CreditCard, Download, FileText, Filter, ImagePlus, MessageCircle, Package, Pencil, Plus, Printer, Search, Star, Trash2, Upload, UserRound, UsersRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { useMoney } from '@/core/dashboard/hooks/useDashboard'
import { isApiError } from '@/shared/api/client'
import { downloadBlob, parseCsv, toCsv } from '@/shared/utils/csv'
import {
  CUSTOMER_TYPES,
  PAGE_SIZE,
  getAllCustomers,
  getCustomer,
  useCustomerPage,
  useCustomerSummary,
  useDeleteCustomer,
  useImportCustomers,
  useSaveCustomer,
  type Customer,
  type CustomerListItem,
  type CustomerType,
  type SaveCustomer,
} from './api'

type CustomerForm = {
  code: string; name: string; arabicName: string; mobile: string; whatsapp: string; email: string; type: CustomerType; points: number
  balance: number; status: boolean; address: string; city: string; country: string; taxNumber: string; creditLimit: number
  paymentTermsDays: number; notes: string
}
type Tab = 'basic' | 'address' | 'credit' | 'loyalty'
type TypeFilter = 'all' | CustomerType

const tabs: Tab[] = ['basic', 'address', 'credit', 'loyalty']
const paymentTermOptions = [0, 7, 15, 30]
const blankForm = (): CustomerForm => ({ code: '', name: '', arabicName: '', mobile: '', whatsapp: '', email: '', type: 'Retail', points: 0, balance: 0, status: true, address: '', city: '', country: '', taxNumber: '', creditLimit: 0, paymentTermsDays: 0, notes: '' })
const fieldClass = 'h-9 w-full rounded-lg border border-slate-200 bg-white px-2.5 text-[11px] text-slate-700 outline-none placeholder:text-slate-400 focus:border-blue-400 focus:ring-2 focus:ring-blue-100'

/** Page buttons like the design: 1 2 3 … last (around the current page when deep). */
function pageList(page: number, pages: number): (number | '…')[] {
  if (pages <= 5) return Array.from({ length: pages }, (_, i) => i + 1)
  const middle = page <= 3 ? [1, 2, 3] : page >= pages - 2 ? [pages - 2, pages - 1] : [page - 1, page, page + 1]
  const list: (number | '…')[] = []
  for (const n of [1, ...middle, pages]) {
    if (list.includes(n)) continue
    const last = list.at(-1)
    if (typeof last === 'number' && n - last > 1) list.push('…')
    list.push(n)
  }
  return list
}

export default function CustomersPage() {
  const { t } = useTranslation('customers')
  const navigate = useNavigate()
  const money = useMoney()
  const [form, setForm] = useState<CustomerForm>(blankForm())
  const [editing, setEditing] = useState<Customer | null>(null)
  const [activeTab, setActiveTab] = useState<Tab>('basic')
  const [view, setView] = useState<'list' | 'form'>('list')
  const [searchDraft, setSearchDraft] = useState('')
  const [query, setQuery] = useState('')
  const [typeFilter, setTypeFilter] = useState<TypeFilter>('all')
  const [page, setPage] = useState(1)
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [message, setMessage] = useState('')
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({})
  const fileInput = useRef<HTMLInputElement>(null)

  const list = useCustomerPage(query, typeFilter === 'all' ? '' : typeFilter, page)
  const summary = useCustomerSummary()
  const save = useSaveCustomer()
  const remove = useDeleteCustomer()
  const importer = useImportCustomers()

  // Search as you type (one request after a short pause).
  useEffect(() => {
    const timer = setTimeout(() => { setQuery(searchDraft.trim()); setPage(1) }, 300)
    return () => clearTimeout(timer)
  }, [searchDraft])

  const customers = list.data?.items ?? []
  const total = list.data?.total ?? 0
  const pages = Math.max(1, Math.ceil(total / PAGE_SIZE))
  const selected = customers.find(customer => customer.id === selectedId) ?? customers[0]
  const update = (key: keyof CustomerForm, value: string | number | boolean) => setForm(current => ({ ...current, [key]: value }))
  const typeLabel = (type: CustomerType) => t(`types.${type}`)
  const errorText = (error: unknown) => (isApiError(error) ? (error.problem.title ?? t('messages.failed')) : t('messages.failed'))

  const openNew = () => { setForm(blankForm()); setEditing(null); setActiveTab('basic'); setMessage(''); setFieldErrors({}); setView('form') }
  const edit = async (row: CustomerListItem) => {
    setSelectedId(row.id); setMessage('')
    try {
      const c = await getCustomer(row.id)
      const address = c.addresses.find(a => a.isDefault) ?? c.addresses[0]
      setForm({
        code: c.code, name: c.name, arabicName: c.nameAr ?? '', mobile: c.phone, whatsapp: c.whatsApp ?? '', email: c.email ?? '', type: c.type,
        points: c.loyaltyPoints, balance: c.openingBalance, status: c.isActive, address: address?.line ?? '', city: address?.city ?? '',
        country: c.country ?? '', taxNumber: c.taxNumber ?? '', creditLimit: c.creditLimit ?? 0, paymentTermsDays: c.paymentTermsDays, notes: c.notes ?? '',
      })
      setEditing(c); setActiveTab('basic'); setFieldErrors({}); setView('form')
    } catch (error) { setMessage(errorText(error)) }
  }

  /** Server field → the tab it is on, so an error opens the right tab. */
  const tabOf = (field: string): Tab =>
    field.startsWith('addresses') || ['country', 'taxNumber'].includes(field) ? 'address'
      : ['creditLimit', 'openingBalance', 'paymentTermsDays'].includes(field) ? 'credit'
        : ['loyaltyPoints', 'notes'].includes(field) ? 'loyalty' : 'basic'

  const submit = (event: FormEvent, andNew = false) => {
    event.preventDefault()
    if (!form.name.trim() || !form.mobile.trim()) { setMessage(t('messages.required')); setActiveTab('basic'); return }
    const keep = editing
    const others = (keep?.addresses ?? []).filter(a => !a.isDefault).map(a => ({ id: a.id, line: a.line, city: a.city ?? undefined, isDefault: false }))
    const defaultAddress = keep?.addresses.find(a => a.isDefault)
    const body: SaveCustomer = {
      code: form.code.trim() || undefined, name: form.name.trim(), nameAr: form.arabicName.trim() || undefined, phone: form.mobile.trim(),
      whatsApp: form.whatsapp.trim() || undefined, email: form.email.trim() || undefined, type: form.type, country: form.country.trim() || undefined,
      taxNumber: form.taxNumber.trim() || undefined, notes: form.notes.trim() || undefined, paymentTermsDays: form.paymentTermsDays,
      openingBalance: form.balance, loyaltyPoints: form.points, isActive: form.status,
      addresses: form.address.trim() ? [{ id: defaultAddress?.id ?? null, line: form.address.trim(), city: form.city.trim() || undefined, isDefault: true }, ...others] : others,
      alternatePhone: keep?.alternatePhone, stateCode: keep?.stateCode, tags: keep?.tags, preferredLanguage: keep?.preferredLanguage,
    }
    // 0 on the form means no limit.
    const creditLimit = form.creditLimit > 0 ? form.creditLimit : null
    save.mutate({ id: keep?.id ?? null, body, creditLimit, creditLimitChanged: creditLimit !== (keep?.creditLimit ?? null) }, {
      onSuccess: (saved) => {
        setSelectedId(saved.id); setMessage(t('messages.saved', { name: saved.name })); setFieldErrors({})
        if (andNew) openNew()
        else setView('list')
      },
      onError: (error) => {
        if (isApiError(error) && error.problem.errors) {
          const errors = Object.fromEntries(Object.entries(error.problem.errors).map(([k, v]) => [k, v[0]]))
          setFieldErrors(errors)
          setActiveTab(tabOf(Object.keys(errors)[0]))
          setMessage(Object.values(errors)[0])
        } else setMessage(errorText(error))
      },
    })
  }

  const removeCustomer = (customer: { id: string; name: string } | null) => {
    if (!customer) { setMessage(t('messages.chooseToDelete')); return }
    if (!window.confirm(t('messages.confirmDelete', { name: customer.name }))) return
    remove.mutate(customer.id, {
      onSuccess: () => {
        if (editing?.id === customer.id) { setEditing(null); setForm(blankForm()); setView('list') }
        setMessage(t('messages.deleted', { name: customer.name }))
      },
      onError: (error) => setMessage(errorText(error)),
    })
  }

  const exportCsv = async () => {
    try {
      const all = await getAllCustomers(query, typeFilter === 'all' ? '' : typeFilter)
      const header = ['code', 'name', 'mobile', 'email', 'type', 'points', 'balance', 'status'].map(k => t(`csv.${k}`))
      const rows = [header, ...all.map(c => [c.code, c.name, c.phone, c.email ?? '', typeLabel(c.type), String(c.loyaltyPoints), c.balance.toFixed(2), t(c.isActive ? 'status.Active' : 'status.Inactive')])]
      downloadBlob(toCsv(rows), 'customer-master.csv')
    } catch (error) { setMessage(errorText(error)) }
  }

  /** CSV with a header row: the export's columns (English or Arabic) or the field names. */
  const importCsv = async (file: File) => {
    if (!file.name.toLowerCase().endsWith('.csv')) { setMessage(t('messages.csvOnly')); return }
    const rows = parseCsv(await file.text())
    if (rows.length < 2) { setMessage(t('messages.importEmpty')); return }
    const header = rows[0].map(h => h.trim().toLowerCase())
    const column = (key: string) => {
      const names = [key.toLowerCase(), t(`csv.${key}`, { lng: 'en' }).toLowerCase(), t(`csv.${key}`, { lng: 'ar' }).toLowerCase()]
      return header.findIndex(h => names.includes(h))
    }
    const at = (row: string[], key: string) => { const i = column(key); return i >= 0 ? (row[i] ?? '').trim() : '' }
    const typeOf = (value: string): CustomerType =>
      CUSTOMER_TYPES.find(type => [type.toLowerCase(), t(`types.${type}`, { lng: 'en' }).toLowerCase(), t(`types.${type}`, { lng: 'ar' })].includes(value.toLowerCase())) ?? 'Retail'
    const inactive = [t('status.Inactive', { lng: 'en' }).toLowerCase(), t('status.Inactive', { lng: 'ar' })]
    const body = rows.slice(1).map(row => ({
      code: at(row, 'code') || undefined, name: at(row, 'name'), phone: at(row, 'mobile'), email: at(row, 'email') || undefined,
      type: typeOf(at(row, 'type')), loyaltyPoints: Number(at(row, 'points')) || 0, openingBalance: Number(at(row, 'balance')) || 0,
      isActive: !inactive.includes(at(row, 'status').toLowerCase()),
    }))
    importer.mutate(body, {
      onSuccess: (result) => setMessage(result.errors.length === 0
        ? t('messages.imported', { count: result.created })
        : t('messages.importedWithErrors', {
          count: result.created,
          failed: new Set(result.errors.map(e => e.row)).size,
          // +1: the file's first line is the header.
          first: `${t('messages.row', { row: result.errors[0].row + 1 })}: ${fieldLabel(result.errors[0].field)}${result.errors[0].message}`,
        })),
      onError: (error) => setMessage(errorText(error)),
    })
  }

  /** "Customer Name: " for an import error on a known field. */
  const fieldLabel = (field: string) => {
    const key = ({ name: 'name', phone: 'mobile', email: 'email', code: 'code', type: 'type', loyaltyPoints: 'points', openingBalance: 'openingBalance' } as Record<string, string>)[field]
    return key ? `${t(`fields.${key}`)} — ` : ''
  }
  const whatsApp = (customer: CustomerListItem) => window.open(`https://wa.me/${customer.phone.replace(/\D/g, '')}`, '_blank', 'noopener')
  const formatPoints = (value: number) => value.toLocaleString()
  const s = summary.data

  return <main className="-mt-6 min-h-full bg-[#f6f8fc] text-[#17243c]">
    <header className="flex flex-col gap-3 border-b border-slate-200 bg-white px-4 py-2 sm:px-6 xl:flex-row xl:items-center xl:justify-between">
      <div><h1 className="text-xl font-bold tracking-tight sm:text-2xl">{view === 'list' ? t('title') : t('createTitle')}</h1><p className="mt-1 text-xs text-slate-500">{view === 'list' ? t('subtitle') : editing ? t('editSubtitle') : t('createSubtitle')}</p></div>
      <div className="flex flex-wrap items-center gap-2">{view === 'list' ? <><label className="flex h-9 min-w-[190px] flex-1 items-center gap-2 rounded-lg bg-slate-50 px-3 text-slate-500 xl:flex-none"><Search size={16}/><input aria-label={t('search')} value={searchDraft} onChange={event => setSearchDraft(event.target.value)} placeholder={t('searchPlaceholder')} className="w-full bg-transparent text-xs outline-none"/></label><button onClick={openNew} className="inline-flex h-9 items-center gap-1.5 rounded-lg bg-blue-600 px-3 text-xs font-semibold text-white hover:bg-blue-700"><Plus size={16}/>{t('add')}</button><button type="button" onClick={() => window.print()} className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50"><Printer size={15}/>{t('print')}</button><button onClick={() => fileInput.current?.click()} disabled={importer.isPending} className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50"><Upload size={15}/>{importer.isPending ? t('importing') : t('import')}</button><input ref={fileInput} type="file" accept=".csv" className="hidden" onChange={event => { const file = event.target.files?.[0]; if (file) void importCsv(file); event.target.value = '' }}/><button onClick={() => void exportCsv()} className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50"><Download size={15}/>{t('export')}</button></> : <button onClick={() => setView('list')} className="h-9 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50">{t('back')}</button>}</div>
    </header>

    <div className="mx-auto max-w-[1600px] px-3 pb-3 pt-2 sm:px-4 sm:pb-4 2xl:px-5 2xl:pb-5">
      {view === 'form' && <form onSubmit={event => submit(event)} className="mx-auto max-w-5xl rounded-2xl border border-slate-200 bg-white p-3 shadow-sm sm:p-4">
        <div className="mb-4 flex items-start justify-between"><div><h2 className="text-sm font-semibold">{editing ? t('form.editTitle') : t('form.newTitle')}</h2><p className="mt-0.5 text-[10px] text-slate-500">{t('createSubtitle')}</p></div><span className="rounded-lg bg-blue-50 px-2.5 py-1 text-[10px] font-medium text-blue-600">{editing ? t('form.editing') : t('form.new')}</span></div>
        <div className="mb-4 grid grid-cols-4 gap-1 rounded-xl bg-slate-100 p-1">{tabs.map(tab => <button type="button" key={tab} onClick={() => setActiveTab(tab)} className={`min-h-9 rounded-lg px-1 text-[9px] font-medium leading-tight ${activeTab === tab ? 'bg-white text-blue-600 shadow-sm' : 'text-slate-500 hover:text-slate-800'}`}>{t(`tabs.${tab}`)}</button>)}</div>
        <div className="mb-4"><h3 className="text-[13px] font-semibold">{t(`tabs.${activeTab}`)}</h3><p className="mt-1 text-[10px] text-slate-500">{t(`tabHints.${activeTab}`)}</p></div>
        <button type="button" onClick={() => setMessage(t('messages.imageSoon'))} className="mb-4 flex h-[68px] w-full items-center gap-3 rounded-xl border border-dashed border-blue-200 bg-slate-50 px-4 text-start hover:bg-blue-50/50"><ImagePlus size={22} className="text-blue-600"/><span><span className="block text-xs font-medium text-blue-600">{t('form.uploadImage')}</span><span className="mt-0.5 block text-[10px] text-slate-500">{t('form.imageHint')}</span></span></button>
        <div className="grid grid-cols-2 gap-x-2.5 gap-y-2.5">
          {activeTab === 'basic' && <>
            <Field label={t('fields.code')} error={fieldErrors.code}><input value={form.code} onChange={event => update('code', event.target.value)} placeholder={t('fields.codeAuto')} dir="ltr" className={fieldClass}/></Field>
            <Field label={t('fields.type')}><select value={form.type} onChange={event => update('type', event.target.value as CustomerType)} className={fieldClass}>{CUSTOMER_TYPES.map(type => <option key={type} value={type}>{typeLabel(type)}</option>)}</select></Field>
            <Field label={`${t('fields.name')} *`} error={fieldErrors.name} wide><input required value={form.name} onChange={event => update('name', event.target.value)} placeholder={t('fields.namePlaceholder')} className={fieldClass}/></Field>
            <Field label={t('fields.arabicName')} error={fieldErrors.nameAr} wide><input dir="auto" value={form.arabicName} onChange={event => update('arabicName', event.target.value)} placeholder="أدخل اسم العميل" className={fieldClass}/></Field>
            <Field label={`${t('fields.mobile')} *`} error={fieldErrors.phone}><input required dir="ltr" value={form.mobile} onChange={event => update('mobile', event.target.value)} placeholder={t('fields.phonePlaceholder')} className={fieldClass}/></Field>
            <Field label={t('fields.whatsapp')} error={fieldErrors.whatsApp}><input dir="ltr" value={form.whatsapp} onChange={event => update('whatsapp', event.target.value)} placeholder={t('fields.phonePlaceholder')} className={fieldClass}/></Field>
            <Field label={t('fields.email')} error={fieldErrors.email} wide><input type="email" dir="ltr" value={form.email} onChange={event => update('email', event.target.value)} placeholder={t('fields.emailPlaceholder')} className={fieldClass}/></Field>
            <div className="col-span-2 rounded-lg bg-slate-50 px-3 py-2.5 text-[11px] text-slate-500">{t('form.typesHint', { types: CUSTOMER_TYPES.map(typeLabel).join(' · ') })}</div>
          </>}
          {activeTab === 'address' && <>
            <Field label={t('fields.address')} error={fieldErrors['addresses[0].line']} wide><input value={form.address} onChange={event => update('address', event.target.value)} placeholder={t('fields.addressPlaceholder')} className={fieldClass}/></Field>
            <Field label={t('fields.city')} error={fieldErrors['addresses[0].city']}><input value={form.city} onChange={event => update('city', event.target.value)} placeholder={t('fields.city')} className={fieldClass}/></Field>
            <Field label={t('fields.country')} error={fieldErrors.country}><input value={form.country} onChange={event => update('country', event.target.value)} placeholder={t('fields.country')} className={fieldClass}/></Field>
            <Field label={t('fields.taxNumber')} error={fieldErrors.taxNumber} wide><input dir="ltr" value={form.taxNumber} onChange={event => update('taxNumber', event.target.value)} placeholder={t('fields.taxPlaceholder')} className={fieldClass}/></Field>
          </>}
          {activeTab === 'credit' && <>
            <Field label={t('fields.creditLimit')} error={fieldErrors.creditLimit}><MoneyInput currency={money.currency} value={form.creditLimit} onChange={value => update('creditLimit', value)}/><span className="mt-1 block text-[10px] font-normal text-slate-400">{t('fields.creditLimitHint')}</span></Field>
            <Field label={t('fields.openingBalance')} error={fieldErrors.openingBalance}><MoneyInput currency={money.currency} value={form.balance} onChange={value => update('balance', value)}/></Field>
            <Field label={t('fields.paymentTerms')} error={fieldErrors.paymentTermsDays} wide><select value={form.paymentTermsDays} onChange={event => update('paymentTermsDays', Number(event.target.value))} className={fieldClass}>{[...new Set([...paymentTermOptions, form.paymentTermsDays])].sort((a, b) => a - b).map(days => <option key={days} value={days}>{days === 0 ? t('terms.dueOnReceipt') : t('terms.net', { days })}</option>)}</select></Field>
          </>}
          {activeTab === 'loyalty' && <>
            <Field label={t('fields.points')} error={fieldErrors.loyaltyPoints}><input type="number" min="0" dir="ltr" value={form.points} onChange={event => update('points', Number(event.target.value))} className={fieldClass}/></Field>
            <Field label={t('fields.status')}><select value={form.status ? 'Active' : 'Inactive'} onChange={event => update('status', event.target.value === 'Active')} className={fieldClass}><option value="Active">{t('status.Active')}</option><option value="Inactive">{t('status.Inactive')}</option></select></Field>
            <Field label={t('fields.notes')} error={fieldErrors.notes} wide><textarea rows={4} value={form.notes} onChange={event => update('notes', event.target.value)} placeholder={t('fields.notesPlaceholder')} className={`${fieldClass} h-auto min-h-24 resize-y py-2`}/></Field>
          </>}
        </div>
        <div className="mt-4">
          <div className="mb-3 flex items-center justify-between border-b border-slate-100 pb-3"><label className="flex cursor-pointer items-center gap-2 text-xs font-medium"><input type="checkbox" checked={form.status} onChange={event => update('status', event.target.checked)} className="size-4 accent-emerald-500"/>{t('form.activeStatus')}</label><span className="text-[10px] text-slate-400">{t('form.availableForSales')}</span></div>
          <div className="grid grid-cols-2 gap-2 sm:grid-cols-4 2xl:grid-cols-2 min-[1700px]:grid-cols-4"><button disabled={save.isPending} className="inline-flex h-9 items-center justify-center gap-1 rounded-lg bg-blue-600 px-2 text-xs font-semibold text-white hover:bg-blue-700"><Check size={14}/>{save.isPending ? t('form.saving') : t('form.save')}</button><button type="button" disabled={save.isPending} onClick={event => submit(event, true)} className="inline-flex h-9 items-center justify-center gap-1 rounded-lg bg-blue-50 px-2 text-[11px] font-medium text-blue-600 hover:bg-blue-100"><Plus size={14}/>{t('form.saveNew')}</button><button type="button" onClick={openNew} className="h-9 rounded-lg border border-slate-200 px-2 text-xs text-slate-600 hover:bg-slate-50">{t('form.clear')}</button><button type="button" onClick={() => removeCustomer(editing)} className="inline-flex h-9 items-center justify-center gap-1 rounded-lg border border-slate-200 px-2 text-xs text-red-600 hover:bg-red-50"><Trash2 size={14}/>{t('form.delete')}</button></div>
        </div>
        {message && <p role="status" className="mt-3 text-[11px] text-slate-500">{message}</p>}
      </form>}

      {view === 'list' && <section className="min-w-0 space-y-3">
        <div className="grid gap-2 overflow-x-auto" style={{ gridTemplateColumns: 'repeat(5, minmax(150px, 1fr))' }}>
          <Metric label={t('metrics.total')} value={s ? s.total.toLocaleString() : '—'} note={t('metrics.totalNote')} icon={<UsersRound size={18}/>} tone="slate"/>
          <Metric label={t('metrics.newThisMonth')} value={s ? s.newThisMonth.toLocaleString() : '—'} note={t('metrics.newNote')} icon={<UserRound size={18}/>} tone="green"/>
          <Metric label={t('metrics.vip')} value={s ? s.vip.toLocaleString() : '—'} note={t('metrics.vipNote')} icon={<Star size={18}/>} tone="amber"/>
          <Metric label={t('metrics.outstanding')} value={s ? money.format(s.outstanding) : '—'} note={t('metrics.outstandingNote', { count: s?.withBalance ?? 0 })} icon={<CircleDollarSign size={18}/>} tone="blue" highlighted/>
          <Metric label={t('metrics.points')} value={s ? t('metrics.pointsValue', { points: formatPoints(s.loyaltyPoints) }) : '—'} note={t('metrics.pointsNote')} icon={<Star size={18}/>} tone="green"/>
        </div>
        <article className="rounded-2xl border border-slate-200 bg-white p-3"><div className="mb-2 flex items-center justify-between"><h2 className="text-sm font-semibold">{t('quick.title')}</h2><span className="text-[10px] text-slate-500">{t('quick.selected', { name: selected?.name ?? t('quick.none') })}</span></div><div className="flex flex-nowrap gap-2 overflow-x-auto"><QuickAction color="blue" icon={<ShoppingCartIcon/>} label={t('quick.newSale')} onClick={() => (selected ? navigate(`/sales/invoices/new?customer=${selected.id}`) : setMessage(t('messages.chooseCustomer')))}/><QuickAction color="green" icon={<MessageCircle size={17}/>} label={t('quick.whatsapp')} onClick={() => (selected ? whatsApp(selected) : setMessage(t('messages.chooseCustomer')))}/><QuickAction color="slate" icon={<FileText size={17}/>} label={t('quick.statement')} onClick={() => setMessage(t('messages.withAccounts'))}/><QuickAction color="blue" icon={<CreditCard size={17}/>} label={t('quick.payment')} onClick={() => setMessage(t('messages.withAccounts'))}/></div>{message && <p role="status" className="mt-2 text-[11px] text-slate-500">{message}</p>}</article>
        <article className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
          <div className="flex flex-col gap-2.5 border-b border-slate-100 px-3 py-3 sm:flex-row sm:items-center sm:justify-between sm:px-4"><div className="flex items-center gap-2"><h2 className="text-sm font-semibold">{t('list.title')}</h2><span className="rounded-md bg-slate-100 px-2 py-0.5 text-[11px] text-slate-500">{total}</span></div><div className="flex items-center gap-2"><label className="flex h-8 min-w-40 flex-1 items-center gap-2 rounded-lg border border-slate-200 px-2.5 text-slate-500 sm:flex-none"><Search size={14}/><input aria-label={t('list.search')} value={searchDraft} onChange={event => setSearchDraft(event.target.value)} placeholder={t('list.search')} className="w-full min-w-0 text-[11px] outline-none"/></label><label className="relative flex h-8 items-center gap-1 rounded-lg border border-slate-200 px-2 text-[11px] text-slate-600"><Filter size={13}/><select aria-label={t('list.typeFilter')} value={typeFilter} onChange={event => { setTypeFilter(event.target.value as TypeFilter); setPage(1) }} className="max-w-24 appearance-none bg-transparent pe-3 outline-none"><option value="all">{t('list.all')}</option>{CUSTOMER_TYPES.map(type => <option key={type} value={type}>{typeLabel(type)}</option>)}</select><ChevronDown size={12} className="pointer-events-none absolute end-2"/></label></div></div>
          <nav className="flex gap-5 border-b border-slate-100 px-3 py-2.5 text-xs sm:px-4">{(['all', ...CUSTOMER_TYPES] as TypeFilter[]).map(tab => <button key={tab} type="button" onClick={() => { setTypeFilter(tab); setPage(1) }} className={typeFilter === tab ? 'font-semibold text-blue-600' : 'text-slate-500 hover:text-slate-800'}>{tab === 'all' ? t('list.all') : typeLabel(tab)}</button>)}</nav>
          <div className="overflow-x-auto"><table className="w-full min-w-[850px] text-start"><thead className="bg-slate-50 text-[9px] font-medium text-slate-500"><tr>{['code', 'name', 'mobile', 'type', 'points', 'balance', 'status', 'actions'].map(item => <th key={item} className="whitespace-nowrap px-3 py-2 text-start">{t(`columns.${item}`)}</th>)}</tr></thead><tbody className="divide-y divide-slate-100">{customers.map(customer => <tr key={customer.id} onClick={() => setSelectedId(customer.id)} className={`cursor-pointer ${selected?.id === customer.id ? 'bg-blue-50/70' : 'hover:bg-slate-50/70'}`}><td className="px-3 py-2.5 text-[11px] text-slate-500" dir="ltr">{customer.code}</td><td className="px-3 py-2.5"><span className="block text-xs font-semibold">{customer.name}</span><span className="mt-0.5 block text-[9px] text-slate-400">{customer.email}</span></td><td className="whitespace-nowrap px-3 py-2.5 text-[11px] text-slate-500" dir="ltr">{customer.phone}</td><td className="px-3 py-2.5"><TypeBadge type={customer.type} label={typeLabel(customer.type)}/></td><td className="px-3 py-2.5 text-[11px] font-medium text-emerald-700"><Star size={12} className="me-1 inline"/>{formatPoints(customer.loyaltyPoints)}</td><td className={`px-3 py-2.5 text-[11px] font-medium ${customer.balance ? 'text-slate-800' : 'text-emerald-700'}`}>{money.format(customer.balance)}</td><td className="px-3 py-2.5"><span className={`rounded-md px-2 py-1 text-[9px] ${customer.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-500'}`}>{t(customer.isActive ? 'status.Active' : 'status.Inactive')}</span></td><td className="px-3 py-2.5"><div className="flex items-center gap-1"><button type="button" title={t('list.edit')} onClick={event => { event.stopPropagation(); void edit(customer) }} aria-label={t('list.editNamed', { name: customer.name })} className="grid size-7 place-items-center rounded-md bg-blue-50 text-brand-700 hover:bg-blue-100"><Pencil size={14}/></button><button type="button" title={t('list.delete')} onClick={event => { event.stopPropagation(); removeCustomer(customer) }} aria-label={t('list.deleteNamed', { name: customer.name })} className="grid size-7 place-items-center rounded-md bg-red-50 text-red-700 hover:bg-red-100"><Trash2 size={14}/></button></div></td></tr>)}{list.isPending && <tr><td colSpan={8} className="px-4 py-8 text-center text-xs text-slate-500">{t('list.loading')}</td></tr>}{list.isError && <tr><td colSpan={8} className="px-4 py-8 text-center text-xs text-red-600">{errorText(list.error)}</td></tr>}{list.isSuccess && customers.length === 0 && <tr><td colSpan={8} className="px-4 py-8 text-center text-xs text-slate-500">{query || typeFilter !== 'all' ? t('list.noMatches') : t('list.empty')}</td></tr>}</tbody></table></div>
          <footer className="flex items-center justify-between px-4 py-3 text-[10px] text-slate-400 sm:px-5"><span>{t('list.showing', { from: total ? (page - 1) * PAGE_SIZE + 1 : 0, to: Math.min(page * PAGE_SIZE, total), total })}</span><div className="flex items-center gap-1"><button type="button" disabled={page <= 1} onClick={() => setPage(page - 1)} aria-label={t('list.previous')} className="rounded-md px-2 py-1 rtl:-scale-x-100">‹</button>{pageList(page, pages).map((n, i) => n === '…' ? <span key={`gap${i}`}>…</span> : <button key={n} type="button" onClick={() => setPage(n)} className={n === page ? 'rounded-md bg-blue-600 px-2.5 py-1 text-white' : 'rounded-md px-2 py-1'}>{n}</button>)}<button type="button" disabled={page >= pages} onClick={() => setPage(page + 1)} aria-label={t('list.next')} className="rounded-md px-2 py-1 rtl:-scale-x-100">›</button></div></footer>
        </article>
      </section>}
    </div>
  </main>
}

function Field({ label, wide, error, children }: { label: string; wide?: boolean; error?: string; children: React.ReactNode }) { return <label className={`block min-w-0 text-[11px] font-medium text-slate-600 ${wide ? 'col-span-2' : ''}`}>{label}<span className="mt-1 block">{children}</span>{error && <span className="mt-1 block text-[10px] font-normal text-red-600">{error}</span>}</label> }
function MoneyInput({ value, currency, onChange }: { value: number; currency: string; onChange: (value: number) => void }) { return <span className="relative block"><span className="absolute start-2 top-1/2 -translate-y-1/2 text-[10px] text-slate-400">{currency}</span><input type="number" min="0" step="0.01" dir="ltr" value={value} onChange={event => onChange(Number(event.target.value))} className={`${fieldClass} ps-10`}/></span> }
function Metric({ label, value, note, icon, tone, highlighted = false }: { label: string; value: string | number; note: string; icon: React.ReactNode; tone: 'slate' | 'green' | 'amber' | 'blue'; highlighted?: boolean }) { const colors = { slate: 'text-slate-500', green: 'text-emerald-700', amber: 'text-amber-700', blue: 'text-blue-600' }; return <article className={`rounded-xl border border-slate-200 p-3 ${highlighted ? 'bg-blue-50' : 'bg-white'}`}><div className="flex items-center justify-between gap-2"><span className="truncate text-[10px] text-slate-500">{label}</span><span className={colors[tone]}>{icon}</span></div><p className={`mt-1 truncate text-lg font-bold tracking-tight ${highlighted ? 'text-blue-600' : 'text-slate-800'}`}>{value}</p><p className={`mt-0.5 truncate text-[9px] ${colors[tone]}`}>{note}</p></article> }
function TypeBadge({ type, label }: { type: CustomerType; label: string }) { const classes = { Retail: 'bg-blue-50 text-blue-600', Wholesale: 'bg-violet-50 text-violet-700', Vip: 'bg-amber-50 text-amber-700' }; return <span className={`rounded-md px-2 py-1 text-[10px] font-medium ${classes[type]}`}>{label}</span> }
function QuickAction({ color, icon, label, onClick }: { color: 'blue' | 'green' | 'slate'; icon: React.ReactNode; label: string; onClick: () => void }) { const classes = { blue: 'bg-blue-50 text-blue-600 hover:bg-blue-100', green: 'bg-emerald-50 text-emerald-700 hover:bg-emerald-100', slate: 'bg-slate-50 text-slate-600 hover:bg-slate-100' }; return <button type="button" onClick={onClick} className={`flex min-h-[54px] min-w-[125px] flex-1 flex-col items-center justify-center gap-1 rounded-lg px-2 py-2 text-[10px] font-medium transition-colors ${classes[color]}`}>{icon}{label}</button> }
function ShoppingCartIcon() { return <Package size={17}/> }
