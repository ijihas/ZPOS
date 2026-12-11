import { useState } from 'react'
import { BatteryFull, BookOpen, Boxes, CircleAlert, CreditCard, Grid2X2, Menu, Package, ReceiptText, RotateCcw, Signal, UserRound, UserRoundPlus, UsersRound, Wifi } from 'lucide-react'

type Tab = 'Dashboard' | 'Customers' | 'Invoice' | 'Stock' | 'Menu'
const routeStops = [
  { name: 'Al Noor Market', location: 'Manama', due: '325.000', status: 'Pending' },
  { name: 'Al Madina Stores', location: 'Juffair', due: '180.000', status: 'Visited' },
  { name: 'Fresh Mart', location: 'Adliya', due: '95.000', status: 'No Order' },
]
const actions = [
  { label: 'New Invoice', icon: ReceiptText, tone: 'primary', tab: 'Invoice' as Tab },
  { label: 'Collection', icon: CreditCard, tone: 'soft', tab: 'Invoice' as Tab },
  { label: 'Sales Return', icon: RotateCcw, tone: 'soft', tab: 'Invoice' as Tab },
  { label: 'Customer Ledger', icon: BookOpen, tone: 'soft', tab: 'Customers' as Tab },
  { label: 'Product Catalogue', icon: Package, tone: 'soft', tab: 'Stock' as Tab },
  { label: 'New Customer', icon: UserRoundPlus, tone: 'soft', tab: 'Customers' as Tab },
]

export default function VanSalesDashboardPage() {
  const [activeTab, setActiveTab] = useState<Tab>('Dashboard')
  const [notice, setNotice] = useState('')
  const today = new Intl.DateTimeFormat('en-GB', { weekday: 'short', day: '2-digit', month: 'short' }).format(new Date(2026, 11, 10))

  return <div className="mx-auto flex min-h-dvh w-full max-w-[430px] flex-col bg-white text-[#172b50] shadow-sm sm:border-x sm:border-slate-200">
    <div className="px-5 pt-[max(env(safe-area-inset-top),8px)]">
      <div className="flex h-7 items-center justify-between px-1 text-[13px] font-semibold text-[#172b50]"><span>9:41</span><span className="flex items-center gap-1.5"><Signal size={15}/><Wifi size={16}/><BatteryFull size={19}/></span></div>
      <header className="flex items-center justify-between py-4"><div><div className="text-[27px] font-bold leading-8 tracking-tight text-[#1765c1]">Zylo POS</div><div className="mt-1 text-[10px] font-bold tracking-[0.32em] text-slate-500">VAN SALES</div></div><div className="flex items-center gap-3"><div className="text-right"><div className="text-sm font-semibold">Ahmed Ali</div><div className="text-xs text-slate-500">Route 01</div></div><div className="grid size-12 place-items-center rounded-full bg-blue-100 text-blue-700"><UserRound size={23}/></div></div></header>
    </div>

    <main className="flex-1 overflow-y-auto px-5 pb-24">
      {activeTab === 'Dashboard' ? <>
        <div className="mb-4 mt-2 flex items-center justify-between"><h1 className="text-[27px] font-bold tracking-tight">Dashboard</h1><span className="text-xs font-medium text-slate-500">{today}</span></div>
        <section aria-label="Today's performance" className="grid grid-cols-2 gap-2.5">
          <MetricCard title="Today's Sales" value="1,250.500" icon={<ReceiptText size={22}/>} tone="blue" featured/>
          <MetricCard title="Collections" value="550.000" icon={<CreditCard size={22}/>} tone="green"/>
          <MetricCard title="Customers Visited" value="18" icon={<UsersRound size={22}/>} tone="orange"/>
          <MetricCard title="Outstanding Balance" value="2,450.000" icon={<CircleAlert size={22}/>} tone="red"/>
        </section>

        <section className="mt-5"><h2 className="mb-3 text-lg font-bold">Quick actions</h2><div className="grid grid-cols-3 gap-2.5">{actions.map(({ label, icon: Icon, tone, tab }) => <button key={label} type="button" onClick={() => { setActiveTab(tab); setNotice(label === 'Collection' ? 'Record a customer collection' : label === 'Sales Return' ? 'Create a sales return' : '') }} className={`flex min-h-[78px] flex-col items-center justify-center gap-2 rounded-2xl px-2 py-2 text-center text-xs font-medium leading-4 transition active:scale-[0.98] ${tone === 'primary' ? 'bg-[#1769c7] text-white shadow-md shadow-blue-200' : 'bg-[#f1f6fc] text-[#36516f] hover:bg-blue-50'}`}><Icon size={22} className={tone === 'primary' ? 'text-white' : 'text-[#1769c7]'}/>{label}</button>)}</div></section>

        <section className="mt-5"><div className="mb-3 flex items-center justify-between"><h2 className="text-lg font-bold">Today's route</h2><button type="button" onClick={() => setActiveTab('Customers')} className="text-xs font-semibold text-[#1769c7]">View all</button></div><div className="space-y-2">{routeStops.map(stop => <RouteCard key={stop.name} {...stop}/>)}</div></section>
      </> : <MobileSection tab={activeTab} notice={notice} onReset={() => { setActiveTab('Dashboard'); setNotice('') }} />}
    </main>

    <nav aria-label="Van sales navigation" className="fixed inset-x-0 bottom-0 z-20 mx-auto w-full max-w-[430px] border-t border-slate-200 bg-white/95 px-2 pb-[max(env(safe-area-inset-bottom),8px)] pt-1.5 backdrop-blur">
      <div className="grid grid-cols-5">{([
        ['Dashboard', Grid2X2], ['Customers', UsersRound], ['Invoice', ReceiptText], ['Stock', Boxes], ['Menu', Menu],
      ] as const).map(([tab, Icon]) => <button key={tab} type="button" aria-current={activeTab === tab ? 'page' : undefined} onClick={() => { setActiveTab(tab); setNotice('') }} className="flex flex-col items-center gap-0.5 text-[10px] font-medium text-slate-500"><span className={`grid size-8 place-items-center rounded-full ${activeTab === tab ? 'bg-blue-100 text-[#1769c7]' : ''}`}><Icon size={20}/></span>{tab}</button>)}</div>
    </nav>
  </div>
}

function MetricCard({ title, value, icon, tone, featured = false }: { title: string; value: string; icon: React.ReactNode; tone: 'blue' | 'green' | 'orange' | 'red'; featured?: boolean }) {
  const colors = { blue: 'bg-blue-50 text-blue-700', green: 'bg-emerald-50 text-emerald-700', orange: 'bg-orange-50 text-orange-700', red: 'bg-rose-50 text-rose-700' }
  return <article className={`min-h-[106px] rounded-2xl border p-3 shadow-[0_4px_12px_rgba(23,43,80,0.04)] ${featured ? 'border-blue-200 bg-[#e4f2ff]' : 'border-slate-200 bg-white'}`}><div className="flex min-h-8 items-start gap-2"><span className={`grid size-8 shrink-0 place-items-center rounded-xl ${colors[tone]}`}>{icon}</span><span className="pt-0.5 text-xs font-medium leading-4 text-[#536984]">{title}</span></div><div className="mt-3 flex items-baseline gap-1.5"><span className="text-[10px] font-medium text-slate-500">{title === 'Customers Visited' ? '' : 'BHD'}</span><span className="text-[21px] font-bold leading-6 tracking-tight tabular-nums text-[#172b50]">{value}</span></div></article>
}

function RouteCard({ name, location, due, status }: { name: string; location: string; due: string; status: string }) {
  const style = status === 'Visited' ? 'bg-emerald-50 text-emerald-700' : status === 'No Order' ? 'bg-rose-50 text-rose-700' : 'bg-slate-100 text-slate-600'
  return <article className="rounded-2xl border border-slate-200 px-3 py-2.5"><div className="flex items-center justify-between gap-2"><h3 className="text-sm font-semibold">{name}</h3><span className={`min-w-[70px] rounded-lg px-2 py-1 text-center text-[11px] font-medium ${style}`}>{status}</span></div><div className="mt-1.5 flex items-center justify-between text-xs text-slate-500"><span>{location}</span><span>Due&nbsp; BHD {due}</span></div></article>
}

function MobileSection({ tab, notice, onReset }: { tab: Tab; notice: string; onReset: () => void }) {
  const title = tab === 'Invoice' ? notice || 'New Invoice' : tab === 'Menu' ? 'Menu' : tab
  return <section className="pt-5"><div className="flex items-center justify-between"><h1 className="text-2xl font-bold">{title}</h1><button type="button" onClick={onReset} className="text-xs font-semibold text-blue-700">Dashboard</button></div>{tab === 'Invoice' ? <div className="mt-4 space-y-3 rounded-2xl border border-slate-200 p-4"><MobileField label="Customer" placeholder="Choose customer"/><MobileField label="Invoice Date" type="date"/><button type="button" className="w-full rounded-xl bg-blue-700 py-3 text-sm font-semibold text-white">Save Invoice</button></div> : tab === 'Customers' ? <div className="mt-4 space-y-2">{['Al Noor Market', 'Al Madina Stores', 'Fresh Mart'].map(customer => <div key={customer} className="rounded-xl border border-slate-200 p-4 text-sm font-medium">{customer}</div>)}</div> : tab === 'Stock' ? <div className="mt-4 space-y-2">{['Fresh Milk 1L', 'Basmati Rice 5KG', 'Water 500ML'].map(product => <div key={product} className="flex items-center gap-3 rounded-xl border border-slate-200 p-4 text-sm"><Package size={18} className="text-blue-700"/>{product}</div>)}</div> : <div className="mt-4 grid grid-cols-2 gap-2">{['New Invoice', 'Collection', 'Sales Return', 'Customer Ledger', 'Product Catalogue', 'New Customer'].map(label => <div key={label} className="rounded-xl bg-slate-50 p-3 text-xs font-medium">{label}</div>)}</div>}</section>
}

function MobileField({ label, placeholder, type = 'text' }: { label: string; placeholder?: string; type?: string }) { return <label className="block text-xs font-medium text-slate-600">{label}<input type={type} placeholder={placeholder} className="mt-1.5 h-10 w-full rounded-lg border border-slate-300 px-3 text-sm text-slate-800"/></label> }
