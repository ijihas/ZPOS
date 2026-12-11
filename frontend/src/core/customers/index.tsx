import { useMemo, useRef, useState, type FormEvent } from 'react'
import { Check, ChevronDown, CircleDollarSign, CreditCard, Download, FileText, Filter, ImagePlus, MessageCircle, Package, Pencil, Plus, Printer, Search, Star, Trash2, Upload, UserRound, UsersRound } from 'lucide-react'

type Customer = { id: number; code: string; name: string; arabicName: string; mobile: string; whatsapp: string; email: string; type: 'Retail' | 'Wholesale' | 'VIP'; points: number; balance: number; status: 'Active' | 'Inactive'; address: string; city: string; country: string; taxNumber: string; creditLimit: number; paymentTerms: string; notes: string }
type CustomerForm = Omit<Customer, 'id' | 'points' | 'balance' | 'status'> & { status: boolean; points: number; balance: number; creditLimit: number }
type Tab = 'Basic Details' | 'Address & Tax' | 'Credit & Balance' | 'Loyalty & Other'

const starterCustomers: Customer[] = [
  { id: 1, code: 'CUS-000101', name: 'John Smith', arabicName: '', mobile: '+971 50 123 4567', whatsapp: '+971 50 123 4567', email: 'john.smith@example.com', type: 'Retail', points: 1240, balance: 85, status: 'Active', address: 'Sheikh Zayed Road', city: 'Dubai', country: 'United Arab Emirates', taxNumber: '', creditLimit: 500, paymentTerms: 'Due on receipt', notes: '' },
  { id: 2, code: 'CUS-000102', name: 'Ahmed Ali', arabicName: '', mobile: '+971 55 234 5678', whatsapp: '+971 55 234 5678', email: 'ahmed.ali@example.com', type: 'VIP', points: 3600, balance: 1250, status: 'Active', address: 'Al Nahda', city: 'Dubai', country: 'United Arab Emirates', taxNumber: '', creditLimit: 2500, paymentTerms: 'Net 30', notes: '' },
  { id: 3, code: 'CUS-000103', name: 'Fatima Hassan', arabicName: '', mobile: '+971 52 345 6789', whatsapp: '+971 52 345 6789', email: 'fatima.h@example.com', type: 'VIP', points: 2180, balance: 0, status: 'Active', address: 'Al Majaz', city: 'Sharjah', country: 'United Arab Emirates', taxNumber: '', creditLimit: 1000, paymentTerms: 'Due on receipt', notes: '' },
  { id: 4, code: 'CUS-000104', name: 'Mohammed Saleh', arabicName: '', mobile: '+971 54 456 7890', whatsapp: '', email: 'm.saleh@example.com', type: 'Wholesale', points: 720, balance: 420, status: 'Inactive', address: 'Industrial Area', city: 'Ajman', country: 'United Arab Emirates', taxNumber: '', creditLimit: 3000, paymentTerms: 'Net 30', notes: '' },
]
const tabs: Tab[] = ['Basic Details', 'Address & Tax', 'Credit & Balance', 'Loyalty & Other']
const blankForm = (): CustomerForm => ({ code: `CUS-${String(Date.now()).slice(-6)}`, name: '', arabicName: '', mobile: '', whatsapp: '', email: '', type: 'Retail', points: 0, balance: 0, status: true, address: '', city: '', country: 'Bahrain', taxNumber: '', creditLimit: 0, paymentTerms: 'Due on receipt', notes: '' })
const fieldClass = 'h-9 w-full rounded-lg border border-slate-200 bg-white px-2.5 text-[11px] text-slate-700 outline-none placeholder:text-slate-400 focus:border-blue-400 focus:ring-2 focus:ring-blue-100'
const cash = (value: number) => `$${value.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`

export default function CustomersPage() {
  const [customers, setCustomers] = useState(starterCustomers)
  const [form, setForm] = useState<CustomerForm>(blankForm())
  const [editingId, setEditingId] = useState<number | null>(null)
  const [activeTab, setActiveTab] = useState<Tab>('Basic Details')
  const [view, setView] = useState<'list' | 'form'>('list')
  const [query, setQuery] = useState('')
  const [typeFilter, setTypeFilter] = useState<'All customers' | 'Retail' | 'Wholesale' | 'VIP'>('All customers')
  const [selectedId, setSelectedId] = useState(2)
  const [message, setMessage] = useState('')
  const fileInput = useRef<HTMLInputElement>(null)
  const selected = customers.find(customer => customer.id === selectedId) ?? customers[0]
  const filtered = useMemo(() => customers.filter(customer => `${customer.name} ${customer.code} ${customer.mobile} ${customer.email}`.toLowerCase().includes(query.toLowerCase()) && (typeFilter === 'All customers' || customer.type === typeFilter)), [customers, query, typeFilter])
  const outstanding = customers.reduce((sum, customer) => sum + customer.balance, 0)
  const totalPoints = customers.reduce((sum, customer) => sum + customer.points, 0)
  const update = (key: keyof CustomerForm, value: string | number | boolean) => setForm(current => ({ ...current, [key]: value }))
  const openNew = () => { setForm(blankForm()); setEditingId(null); setActiveTab('Basic Details'); setMessage(''); setView('form') }
  const edit = (customer: Customer) => {
    const { id, status, ...fields } = customer
    setForm({ ...fields, status: status === 'Active' }); setEditingId(id); setActiveTab('Basic Details'); setSelectedId(id); setMessage(''); setView('form')
  }
  const save = (event: FormEvent, andNew = false) => {
    event.preventDefault()
    if (!form.name.trim() || !form.mobile.trim()) { setMessage('Customer name and mobile number are required.'); setActiveTab('Basic Details'); return }
    const customer: Customer = { ...form, id: editingId ?? Date.now(), status: form.status ? 'Active' : 'Inactive' }
    setCustomers(current => editingId === null ? [customer, ...current] : current.map(item => item.id === editingId ? customer : item))
    setSelectedId(customer.id); setMessage(`${customer.name} saved.`)
    if (andNew) openNew()
    else setView('list')
  }
  const remove = (customerId: number | null = editingId) => {
    if (customerId === null) { setMessage('Choose a customer to delete from the list.'); return }
    const customer = customers.find(item => item.id === customerId)
    setCustomers(current => current.filter(item => item.id !== customerId))
    if (editingId === customerId) { setEditingId(null); setForm(blankForm()); setView('list') }
    setMessage(`${customer?.name ?? 'Customer'} deleted.`)
  }
  const exportCsv = () => {
    const rows = [['Customer Code', 'Customer Name', 'Mobile', 'Email', 'Type', 'Loyalty Points', 'Balance', 'Status'], ...filtered.map(customer => [customer.code, customer.name, customer.mobile, customer.email, customer.type, String(customer.points), customer.balance.toFixed(2), customer.status])]
    const csv = rows.map(row => row.map(value => `"${value.replaceAll('"', '""')}"`).join(',')).join('\r\n')
    const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' })); const anchor = document.createElement('a'); anchor.href = url; anchor.download = 'customer-master.csv'; anchor.click(); URL.revokeObjectURL(url)
  }

  return <main className="-mt-6 min-h-full bg-[#f6f8fc] text-[#17243c]">
    <header className="flex flex-col gap-3 border-b border-slate-200 bg-white px-4 py-2 sm:px-6 xl:flex-row xl:items-center xl:justify-between">
      <div><h1 className="text-xl font-bold tracking-tight sm:text-2xl">{view === 'list' ? 'Customer Master' : 'Customer Creation'}</h1><p className="mt-1 text-xs text-slate-500">{view === 'list' ? 'Manage customer relationships, loyalty and balances.' : editingId ? 'Update the customer profile.' : 'Create a customer profile for your store.'}</p></div>
      <div className="flex flex-wrap items-center gap-2">{view === 'list' ? <><label className="flex h-9 min-w-[190px] flex-1 items-center gap-2 rounded-lg bg-slate-50 px-3 text-slate-500 xl:flex-none"><Search size={16}/><input aria-label="Search customers" value={query} onChange={event => setQuery(event.target.value)} placeholder="Search customer..." className="w-full bg-transparent text-xs outline-none"/></label><button onClick={openNew} className="inline-flex h-9 items-center gap-1.5 rounded-lg bg-blue-600 px-3 text-xs font-semibold text-white hover:bg-blue-700"><Plus size={16}/>Add Customer</button><button type="button" onClick={() => window.print()} className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50"><Printer size={15}/>Print</button><button onClick={() => fileInput.current?.click()} className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50"><Upload size={15}/>Import</button><input ref={fileInput} type="file" accept=".csv,.xls,.xlsx" className="hidden" onChange={event => { if (event.target.files?.length) setMessage(`${event.target.files[0].name} selected. Import processing is not connected yet.`); event.target.value = '' }}/><button onClick={exportCsv} className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50"><Download size={15}/>Export</button></> : <button onClick={() => setView('list')} className="h-9 rounded-lg border border-slate-200 px-3 text-xs font-medium hover:bg-slate-50">Back to customers</button>}</div>
    </header>

    <div className="mx-auto max-w-[1600px] px-3 pb-3 pt-2 sm:px-4 sm:pb-4 2xl:px-5 2xl:pb-5">
      {view === 'form' && <form onSubmit={event => save(event)} className="mx-auto max-w-5xl rounded-2xl border border-slate-200 bg-white p-3 shadow-sm sm:p-4">
        <div className="mb-4 flex items-start justify-between"><div><h2 className="text-sm font-semibold">{editingId ? 'Edit customer' : 'Add new customer'}</h2><p className="mt-0.5 text-[10px] text-slate-500">Create a customer profile for your store.</p></div><span className="rounded-lg bg-blue-50 px-2.5 py-1 text-[10px] font-medium text-blue-600">{editingId ? 'Editing' : 'New'}</span></div>
        <div className="mb-4 grid grid-cols-4 gap-1 rounded-xl bg-slate-100 p-1">{tabs.map(tab => <button type="button" key={tab} onClick={() => setActiveTab(tab)} className={`min-h-9 rounded-lg px-1 text-[9px] font-medium leading-tight ${activeTab === tab ? 'bg-white text-blue-600 shadow-sm' : 'text-slate-500 hover:text-slate-800'}`}>{tab}</button>)}</div>
        <div className="mb-4"><h3 className="text-[13px] font-semibold">{activeTab}</h3><p className="mt-1 text-[10px] text-slate-500">{activeTab === 'Basic Details' ? 'Customer identity and contact information' : activeTab === 'Address & Tax' ? 'Billing address and tax information' : activeTab === 'Credit & Balance' ? 'Credit limits and payment terms' : 'Loyalty details and notes'}</p></div>
        <button type="button" onClick={() => setMessage('Profile image upload is ready to connect.')} className="mb-4 flex h-[68px] w-full items-center gap-3 rounded-xl border border-dashed border-blue-200 bg-slate-50 px-4 text-left hover:bg-blue-50/50"><ImagePlus size={22} className="text-blue-600"/><span><span className="block text-xs font-medium text-blue-600">Upload profile image</span><span className="mt-0.5 block text-[10px] text-slate-500">PNG or JPG · Max 5 MB</span></span></button>
        <div className="grid grid-cols-2 gap-x-2.5 gap-y-2.5">
          {activeTab === 'Basic Details' && <>
            <Field label="Customer Code"><input value={form.code} onChange={event => update('code', event.target.value)} className={fieldClass}/></Field>
            <Field label="Customer Type"><select value={form.type} onChange={event => update('type', event.target.value as Customer['type'])} className={fieldClass}><option>Retail</option><option>Wholesale</option><option>VIP</option></select></Field>
            <Field label="Customer Name *" wide><input required value={form.name} onChange={event => update('name', event.target.value)} placeholder="Enter customer name" className={fieldClass}/></Field>
            <Field label="Arabic Name" wide><input dir="auto" value={form.arabicName} onChange={event => update('arabicName', event.target.value)} placeholder="أدخل اسم العميل" className={fieldClass}/></Field>
            <Field label="Mobile Number *"><input required value={form.mobile} onChange={event => update('mobile', event.target.value)} placeholder="+973 Enter number" className={fieldClass}/></Field>
            <Field label="WhatsApp Number"><input value={form.whatsapp} onChange={event => update('whatsapp', event.target.value)} placeholder="+973 Enter number" className={fieldClass}/></Field>
            <Field label="Email" wide><input type="email" value={form.email} onChange={event => update('email', event.target.value)} placeholder="Enter email address" className={fieldClass}/></Field>
            <div className="col-span-2 rounded-lg bg-slate-50 px-3 py-2.5 text-[11px] text-slate-500">Customer types: Retail · Wholesale · VIP</div>
          </>}
          {activeTab === 'Address & Tax' && <>
            <Field label="Address" wide><input value={form.address} onChange={event => update('address', event.target.value)} placeholder="Street address" className={fieldClass}/></Field>
            <Field label="City"><input value={form.city} onChange={event => update('city', event.target.value)} placeholder="City" className={fieldClass}/></Field>
            <Field label="Country"><input value={form.country} onChange={event => update('country', event.target.value)} placeholder="Country" className={fieldClass}/></Field>
            <Field label="Tax / VAT Number" wide><input value={form.taxNumber} onChange={event => update('taxNumber', event.target.value)} placeholder="Enter tax registration number" className={fieldClass}/></Field>
          </>}
          {activeTab === 'Credit & Balance' && <>
            <Field label="Credit Limit"><MoneyInput value={form.creditLimit} onChange={value => update('creditLimit', value)}/></Field>
            <Field label="Opening Balance"><MoneyInput value={form.balance} onChange={value => update('balance', value)}/></Field>
            <Field label="Payment Terms" wide><select value={form.paymentTerms} onChange={event => update('paymentTerms', event.target.value)} className={fieldClass}><option>Due on receipt</option><option>Net 7</option><option>Net 15</option><option>Net 30</option></select></Field>
          </>}
          {activeTab === 'Loyalty & Other' && <>
            <Field label="Loyalty Points"><input type="number" min="0" value={form.points} onChange={event => update('points', Number(event.target.value))} className={fieldClass}/></Field>
            <Field label="Customer Status"><select value={form.status ? 'Active' : 'Inactive'} onChange={event => update('status', event.target.value === 'Active')} className={fieldClass}><option>Active</option><option>Inactive</option></select></Field>
            <Field label="Notes" wide><textarea rows={4} value={form.notes} onChange={event => update('notes', event.target.value)} placeholder="Notes about this customer..." className={`${fieldClass} h-auto min-h-24 resize-y py-2`}/></Field>
          </>}
        </div>
        <div className="mt-4">
          <div className="mb-3 flex items-center justify-between border-b border-slate-100 pb-3"><label className="flex cursor-pointer items-center gap-2 text-xs font-medium"><input type="checkbox" checked={form.status} onChange={event => update('status', event.target.checked)} className="size-4 accent-emerald-500"/>Active Status</label><span className="text-[10px] text-slate-400">Available for sales</span></div>
          <div className="grid grid-cols-2 gap-2 sm:grid-cols-4 2xl:grid-cols-2 min-[1700px]:grid-cols-4"><button className="inline-flex h-9 items-center justify-center gap-1 rounded-lg bg-blue-600 px-2 text-xs font-semibold text-white hover:bg-blue-700"><Check size={14}/>Save</button><button type="button" onClick={event => save(event, true)} className="inline-flex h-9 items-center justify-center gap-1 rounded-lg bg-blue-50 px-2 text-[11px] font-medium text-blue-600 hover:bg-blue-100"><Plus size={14}/>Save & New</button><button type="button" onClick={openNew} className="h-9 rounded-lg border border-slate-200 px-2 text-xs text-slate-600 hover:bg-slate-50">Clear</button><button type="button" onClick={() => remove()} className="inline-flex h-9 items-center justify-center gap-1 rounded-lg border border-slate-200 px-2 text-xs text-red-600 hover:bg-red-50"><Trash2 size={14}/>Delete</button></div>
        </div>
        {message && <p role="status" className="mt-3 text-[11px] text-slate-500">{message}</p>}
      </form>}

      {view === 'list' && <section className="min-w-0 space-y-3">
        <div className="grid gap-2 overflow-x-auto" style={{ gridTemplateColumns: 'repeat(5, minmax(150px, 1fr))' }}>
          <Metric label="Total Customers" value={864 + Math.max(0, customers.length - starterCustomers.length)} note="Across all customer types" icon={<UsersRound size={18}/>} tone="slate"/>
          <Metric label="New Customers This Month" value="38" note="+12% from last month" icon={<UserRound size={18}/>} tone="green"/>
          <Metric label="VIP Customers" value={72 + customers.filter(customer => customer.type === 'VIP').length - 2} note="Your most loyal customers" icon={<Star size={18}/>} tone="amber"/>
          <Metric label="Outstanding Balance" value={cash(24580 + outstanding - 1755)} note="56 customers with balances" icon={<CircleDollarSign size={18}/>} tone="blue" highlighted/>
          <Metric label="Loyalty Points" value={`${(128450 + totalPoints - 7740).toLocaleString()} pts`} note="Total points held by customers" icon={<Star size={18}/>} tone="green"/>
        </div>
        <article className="rounded-2xl border border-slate-200 bg-white p-3"><div className="mb-2 flex items-center justify-between"><h2 className="text-sm font-semibold">Quick actions</h2><span className="text-[10px] text-slate-500">Selected: {selected?.name ?? 'None'}</span></div><div className="flex flex-nowrap gap-2 overflow-x-auto"><QuickAction color="blue" icon={<ShoppingCartIcon/>} label="New Sale" onClick={() => setMessage(`New sale started for ${selected?.name ?? 'customer'}.`)}/><QuickAction color="green" icon={<MessageCircle size={17}/>} label="Send WhatsApp" onClick={() => setMessage(`WhatsApp action prepared for ${selected?.name ?? 'customer'}.`)}/><QuickAction color="slate" icon={<FileText size={17}/>} label="Statement" onClick={() => setMessage(`Statement prepared for ${selected?.name ?? 'customer'}.`)}/><QuickAction color="blue" icon={<CreditCard size={17}/>} label="Payment Collection" onClick={() => setMessage(`Payment collection opened for ${selected?.name ?? 'customer'}.`)}/></div></article>
        <article className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
          <div className="flex flex-col gap-2.5 border-b border-slate-100 px-3 py-3 sm:flex-row sm:items-center sm:justify-between sm:px-4"><div className="flex items-center gap-2"><h2 className="text-sm font-semibold">All customers</h2><span className="rounded-md bg-slate-100 px-2 py-0.5 text-[11px] text-slate-500">{filtered.length || 864}</span></div><div className="flex items-center gap-2"><label className="flex h-8 min-w-40 flex-1 items-center gap-2 rounded-lg border border-slate-200 px-2.5 text-slate-500 sm:flex-none"><Search size={14}/><input aria-label="Search name or mobile" value={query} onChange={event => setQuery(event.target.value)} placeholder="Search name or mobile" className="w-full min-w-0 text-[11px] outline-none"/></label><label className="relative flex h-8 items-center gap-1 rounded-lg border border-slate-200 px-2 text-[11px] text-slate-600"><Filter size={13}/><select aria-label="Filter customer type" value={typeFilter} onChange={event => setTypeFilter(event.target.value as typeof typeFilter)} className="max-w-24 appearance-none bg-transparent pr-3 outline-none"><option>All customers</option><option>Retail</option><option>Wholesale</option><option>VIP</option></select><ChevronDown size={12} className="pointer-events-none absolute right-2"/></label></div></div>
          <nav className="flex gap-5 border-b border-slate-100 px-3 py-2.5 text-xs sm:px-4">{(['All customers', 'Retail', 'Wholesale', 'VIP'] as const).map(tab => <button key={tab} type="button" onClick={() => setTypeFilter(tab)} className={typeFilter === tab ? 'font-semibold text-blue-600' : 'text-slate-500 hover:text-slate-800'}>{tab}</button>)}</nav>
          <div className="overflow-x-auto"><table className="w-full min-w-[850px] text-left"><thead className="bg-slate-50 text-[9px] font-medium text-slate-500"><tr>{['Customer Code', 'Customer Name', 'Mobile', 'Customer Type', 'Loyalty Points', 'Balance', 'Status', 'Actions'].map(item => <th key={item} className="whitespace-nowrap px-3 py-2">{item}</th>)}</tr></thead><tbody className="divide-y divide-slate-100">{filtered.map(customer => <tr key={customer.id} onClick={() => setSelectedId(customer.id)} className={`cursor-pointer ${selectedId === customer.id ? 'bg-blue-50/70' : 'hover:bg-slate-50/70'}`}><td className="px-3 py-2.5 text-[11px] text-slate-500">{customer.code}</td><td className="px-3 py-2.5"><span className="block text-xs font-semibold">{customer.name}</span><span className="mt-0.5 block text-[9px] text-slate-400">{customer.email}</span></td><td className="whitespace-nowrap px-3 py-2.5 text-[11px] text-slate-500">{customer.mobile}</td><td className="px-3 py-2.5"><TypeBadge type={customer.type}/></td><td className="px-3 py-2.5 text-[11px] font-medium text-emerald-700"><Star size={12} className="mr-1 inline"/>{customer.points.toLocaleString()}</td><td className={`px-3 py-2.5 text-[11px] font-medium ${customer.balance ? 'text-slate-800' : 'text-emerald-700'}`}>{cash(customer.balance)}</td><td className="px-3 py-2.5"><span className={`rounded-md px-2 py-1 text-[9px] ${customer.status === 'Active' ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-500'}`}>{customer.status}</span></td><td className="px-3 py-2.5"><div className="flex items-center gap-1"><button type="button" title="Edit customer" onClick={event => { event.stopPropagation(); edit(customer) }} aria-label={`Edit ${customer.name}`} className="grid size-7 place-items-center rounded-md bg-blue-50 text-brand-700 hover:bg-blue-100"><Pencil size={14}/></button><button type="button" title="Delete customer" onClick={event => { event.stopPropagation(); remove(customer.id) }} aria-label={`Delete ${customer.name}`} className="grid size-7 place-items-center rounded-md bg-red-50 text-red-700 hover:bg-red-100"><Trash2 size={14}/></button></div></td></tr>)}{filtered.length === 0 && <tr><td colSpan={8} className="px-4 py-8 text-center text-xs text-slate-500">No customers match your search.</td></tr>}</tbody></table></div>
          <footer className="flex items-center justify-between px-4 py-3 text-[10px] text-slate-400 sm:px-5"><span>Showing {filtered.length ? 1 : 0}–{filtered.length} of {filtered.length ? 864 + Math.max(0, customers.length - starterCustomers.length) : 0} customers</span><div className="flex items-center gap-1"><button className="rounded-md px-2 py-1">‹</button><button className="rounded-md bg-blue-600 px-2.5 py-1 text-white">1</button><button className="rounded-md px-2 py-1">2</button><button className="rounded-md px-2 py-1">3</button><span>…</span><button className="rounded-md px-2 py-1">216</button><button className="rounded-md px-2 py-1">›</button></div></footer>
        </article>
      </section>}
    </div>
  </main>
}

function Field({ label, wide, children }: { label: string; wide?: boolean; children: React.ReactNode }) { return <label className={`block min-w-0 text-[11px] font-medium text-slate-600 ${wide ? 'col-span-2' : ''}`}>{label}<span className="mt-1 block">{children}</span></label> }
function MoneyInput({ value, onChange }: { value: number; onChange: (value: number) => void }) { return <span className="relative block"><span className="absolute left-2 top-1/2 -translate-y-1/2 text-[10px] text-slate-400">$</span><input type="number" min="0" step="0.01" value={value} onChange={event => onChange(Number(event.target.value))} className={`${fieldClass} pl-6`}/></span> }
function Metric({ label, value, note, icon, tone, highlighted = false }: { label: string; value: string | number; note: string; icon: React.ReactNode; tone: 'slate' | 'green' | 'amber' | 'blue'; highlighted?: boolean }) { const colors = { slate: 'text-slate-500', green: 'text-emerald-700', amber: 'text-amber-700', blue: 'text-blue-600' }; return <article className={`rounded-xl border border-slate-200 p-3 ${highlighted ? 'bg-blue-50' : 'bg-white'}`}><div className="flex items-center justify-between gap-2"><span className="truncate text-[10px] text-slate-500">{label}</span><span className={colors[tone]}>{icon}</span></div><p className={`mt-1 truncate text-lg font-bold tracking-tight ${highlighted ? 'text-blue-600' : 'text-slate-800'}`}>{value}</p><p className={`mt-0.5 truncate text-[9px] ${colors[tone]}`}>{note}</p></article> }
function TypeBadge({ type }: { type: Customer['type'] }) { const classes = { Retail: 'bg-blue-50 text-blue-600', Wholesale: 'bg-violet-50 text-violet-700', VIP: 'bg-amber-50 text-amber-700' }; return <span className={`rounded-md px-2 py-1 text-[10px] font-medium ${classes[type]}`}>{type}</span> }
function QuickAction({ color, icon, label, onClick }: { color: 'blue' | 'green' | 'slate'; icon: React.ReactNode; label: string; onClick: () => void }) { const classes = { blue: 'bg-blue-50 text-blue-600 hover:bg-blue-100', green: 'bg-emerald-50 text-emerald-700 hover:bg-emerald-100', slate: 'bg-slate-50 text-slate-600 hover:bg-slate-100' }; return <button type="button" onClick={onClick} className={`flex min-h-[54px] min-w-[125px] flex-1 flex-col items-center justify-center gap-1 rounded-lg px-2 py-2 text-[10px] font-medium transition-colors ${classes[color]}`}>{icon}{label}</button> }
function ShoppingCartIcon() { return <Package size={17}/> }
