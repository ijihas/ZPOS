import { useMemo, useState, type ReactNode } from 'react'
import { ArrowDownToLine, ArrowUpRight, Banknote, CirclePlus, Ellipsis, Search, SlidersHorizontal, Wallet, Landmark } from 'lucide-react'
import { Button } from '@/shared/ui'

type Account = { code: string; name: string; type: string; balance: number; updated: string }

const accounts: Account[] = [
  { code: '1000', name: 'Cash on hand', type: 'Cash and cash equivalents', balance: 2_480.750, updated: 'Today, 10:42 AM' },
  { code: '1010', name: 'Bank of Bahrain', type: 'Bank', balance: 12_850.000, updated: 'Today, 9:18 AM' },
  { code: '1100', name: 'Accounts receivable', type: 'Accounts receivable', balance: 3_245.500, updated: 'Today, 8:30 AM' },
  { code: '2000', name: 'Accounts payable', type: 'Accounts payable', balance: -1_860.000, updated: 'Yesterday' },
  { code: '4000', name: 'Retail sales', type: 'Revenue', balance: -18_640.250, updated: 'Today, 10:42 AM' },
  { code: '5100', name: 'Cost of goods sold', type: 'Cost of sales', balance: 9_225.000, updated: 'Today, 10:42 AM' },
]

const transactions = [
  { label: 'Sales invoice SI-2026-000125', date: 'Today, 10:42 AM', amount: '+ BHD 17.875', positive: true },
  { label: 'Supplier payment · Gulf Foods', date: 'Today, 9:18 AM', amount: '− BHD 248.000', positive: false },
  { label: 'Customer receipt · INV-00124', date: 'Today, 8:30 AM', amount: '+ BHD 62.500', positive: true },
]

const money = (value: number) => `${value < 0 ? '− ' : ''}BHD ${Math.abs(value).toLocaleString('en-BH', { minimumFractionDigits: 3, maximumFractionDigits: 3 })}`

export default function AccountsPage() {
  const [query, setQuery] = useState('')
  const [activeType, setActiveType] = useState('All accounts')
  const tabs = ['All accounts', 'Assets', 'Liabilities', 'Income', 'Expenses']
  const filtered = useMemo(() => accounts.filter((account) =>
    (activeType === 'All accounts' || (activeType === 'Assets' && ['Cash and cash equivalents', 'Bank', 'Accounts receivable'].includes(account.type)) || (activeType === 'Liabilities' && account.type === 'Accounts payable') || (activeType === 'Income' && account.type === 'Revenue') || (activeType === 'Expenses' && account.type === 'Cost of sales')) &&
    `${account.name} ${account.code} ${account.type}`.toLowerCase().includes(query.toLowerCase()),
  ), [activeType, query])

  return (
    <div className="mx-auto max-w-[1500px] space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <p className="text-sm text-slate-500">Finance / Accounts</p>
          <h1 className="mt-1 text-3xl font-bold tracking-tight text-slate-900">Accounts</h1>
          <p className="mt-1 text-sm text-slate-500">Track your balances and review account activity.</p>
        </div>
        <div className="flex gap-2">
          <Button variant="outline"><ArrowDownToLine size={16} /> Export</Button>
          <Button><CirclePlus size={16} /> New account</Button>
        </div>
      </header>

      <section className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4" aria-label="Account balances">
        <Summary icon={<Landmark size={18} />} label="Total assets" amount="BHD 18,576.250" detail="Cash, bank and receivables" />
        <Summary icon={<Banknote size={18} />} label="Cash and bank" amount="BHD 15,330.750" detail="Across 2 accounts" />
        <Summary icon={<Wallet size={18} />} label="Receivables" amount="BHD 3,245.500" detail="12 open customer balances" />
        <Summary icon={<ArrowUpRight size={18} />} label="Net income · this month" amount="BHD 9,415.250" detail="Revenue less expenses" />
      </section>

      <div className="grid items-start gap-5 xl:grid-cols-[minmax(0,1fr)_340px]">
        <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-5 py-4">
            <div><h2 className="text-lg font-semibold text-slate-900">Chart of accounts</h2><p className="mt-0.5 text-sm text-slate-500">Your accounts and current balances.</p></div>
            <Button variant="outline" size="sm"><SlidersHorizontal size={15} /> Customize</Button>
          </div>
          <div className="flex flex-col gap-3 border-b border-slate-200 p-4 lg:flex-row lg:items-center lg:justify-between">
            <div className="flex flex-wrap gap-1 rounded-lg bg-slate-100 p-1">
              {tabs.map((tab) => <button key={tab} type="button" onClick={() => setActiveType(tab)} className={`rounded-md px-3 py-1.5 text-xs font-medium transition ${activeType === tab ? 'bg-white text-brand-700 shadow-sm' : 'text-slate-600 hover:text-slate-900'}`}>{tab}</button>)}
            </div>
            <label className="relative min-w-56 lg:w-64">
              <Search size={16} className="absolute start-3 top-1/2 -translate-y-1/2 text-slate-400" />
              <input value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Search accounts" className="h-9 w-full rounded-lg border border-slate-300 ps-9 pe-3 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-100" />
            </label>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full min-w-[620px] text-left text-sm">
              <thead className="bg-slate-100 text-xs font-semibold uppercase tracking-wide text-slate-600"><tr><th className="px-5 py-3">Account</th><th className="px-5 py-3">Type</th><th className="px-5 py-3">Last activity</th><th className="px-5 py-3 text-right">Balance</th><th className="px-5 py-3" /></tr></thead>
              <tbody className="divide-y divide-slate-200">
                {filtered.map((account) => <tr key={account.code} className="hover:bg-slate-50/70">
                  <td className="px-5 py-4"><div className="flex items-center gap-3"><span className="grid size-9 place-items-center rounded-lg bg-blue-50 text-brand-700"><Landmark size={17} /></span><span><span className="block font-medium text-slate-900">{account.name}</span><span className="mt-0.5 block font-mono text-xs text-slate-500">{account.code}</span></span></div></td>
                  <td className="px-5 py-4 text-slate-600">{account.type}</td>
                  <td className="px-5 py-4 text-xs text-slate-500">{account.updated}</td>
                  <td className={`px-5 py-4 text-right font-semibold tabular-nums ${account.balance < 0 ? 'text-slate-700' : 'text-slate-900'}`}>{money(account.balance)}</td>
                  <td className="px-5 py-4 text-right"><button aria-label={`More actions for ${account.name}`} className="rounded-md p-1.5 text-slate-500 hover:bg-slate-100"><Ellipsis size={18} /></button></td>
                </tr>)}
                {filtered.length === 0 && <tr><td colSpan={5} className="px-5 py-12 text-center text-sm text-slate-500">No accounts match “{query}”.</td></tr>}
              </tbody>
            </table>
          </div>
          <div className="border-t border-slate-200 px-5 py-3 text-xs text-slate-500">Showing {filtered.length} of 24 accounts</div>
        </section>

        <aside className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          <div className="border-b border-slate-200 bg-slate-100/80 px-5 py-4"><h2 className="font-semibold text-slate-900">Recent activity</h2><p className="mt-0.5 text-xs text-slate-500">Latest account transactions</p></div>
          <div className="divide-y divide-slate-100">
            {transactions.map((transaction) => <article key={transaction.label} className="px-5 py-4"><p className="text-sm font-medium text-slate-800">{transaction.label}</p><div className="mt-2 flex items-center justify-between gap-2"><span className="text-xs text-slate-500">{transaction.date}</span><span className={`text-xs font-semibold tabular-nums ${transaction.positive ? 'text-emerald-700' : 'text-slate-700'}`}>{transaction.amount}</span></div></article>)}
          </div>
          <button type="button" className="w-full border-t border-slate-200 px-5 py-3 text-sm font-medium text-brand-700 hover:bg-slate-50">View all transactions</button>
        </aside>
      </div>
    </div>
  )
}

function Summary({ icon, label, amount, detail }: { icon: ReactNode; label: string; amount: string; detail: string }) {
  return <article className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm"><div className="flex items-center gap-2 text-sm text-slate-500"><span className="grid size-8 place-items-center rounded-lg bg-blue-50 text-brand-700">{icon}</span>{label}</div><p className="mt-3 text-xl font-semibold tracking-tight text-slate-900">{amount}</p><p className="mt-1 text-xs text-slate-500">{detail}</p></article>
}
