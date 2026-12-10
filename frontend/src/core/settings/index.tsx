import { useEffect, useMemo, useState, type ReactNode } from 'react'
import { useSearchParams } from 'react-router'
import { ArrowLeftRight, Bell, Boxes, ChevronDown, CircleHelp, Download, Globe2, Hash, Monitor, Percent, Plug, Printer, ReceiptText, RotateCcw, Search, Shield, ShoppingBag, SlidersHorizontal } from 'lucide-react'

type Category = 'General' | 'Transactions' | 'Purchases' | 'Sales' | 'Inventory' | 'POS' | 'Reports' | 'Tax & VAT' | 'Numbering' | 'Printing' | 'Notifications' | 'Integrations' | 'Security'
type Setting = { id: string; category: Category; name: string; description: string; kind: 'select' | 'toggle' | 'number' | 'text'; value: string | boolean; options?: string[] }

const categories: Category[] = ['General', 'Transactions', 'Purchases', 'Sales', 'Inventory', 'POS', 'Reports', 'Tax & VAT', 'Numbering', 'Printing', 'Notifications', 'Integrations', 'Security']
const optionList: Record<Category, Array<[string, string, Setting['kind'], string | boolean, string[]?]>> = {
  General: [
    ['Default Language', 'Set the default language of the application.', 'select', 'English', ['English', 'Arabic']],
    ['Enable Arabic Interface', 'Allow the application to be displayed in Arabic.', 'toggle', false],
    ['Enable Right-to-Left Layout', 'Use a right-to-left layout for Arabic.', 'toggle', false],
    ['Date Format', 'Select the date format used across the application.', 'select', 'DD/MM/YYYY', ['DD/MM/YYYY', 'MM/DD/YYYY', 'YYYY-MM-DD']],
    ['Currency Decimal Places', 'Select the number of decimal places used for currency.', 'number', '3'],
  ],
  Transactions: [
    ['Allow Transaction Editing', 'Allow saved transactions to be edited.', 'toggle', true],
    ['Allow Transaction Deletion', 'Allow permitted transactions to be deleted.', 'toggle', false],
    ['Require Supervisor PIN Before Deletion', 'Ask for a supervisor PIN before deleting a transaction.', 'toggle', true],
    ['Allow Backdated Transactions', 'Allow transactions to be entered for an earlier date.', 'toggle', false],
  ],
  Purchases: [
    ['Require Purchase Approval', 'Require approval before purchase orders are confirmed.', 'toggle', true],
    ['Default Purchase Warehouse', 'Choose the default destination warehouse.', 'select', 'Main Warehouse', ['Main Warehouse', 'Manama Branch', 'Riffa Store']],
    ['Allow Purchase Order Editing', 'Allow saved purchase orders to be edited.', 'toggle', true],
    ['Purchase Reference Prefix', 'Prefix used for purchase references.', 'text', 'PO'],
  ],
  Sales: [
    ['Allow Sales Discount', 'Allow discounts on sales transactions.', 'toggle', true],
    ['Maximum Sales Discount', 'Set the maximum permitted discount percentage.', 'number', '25'],
    ['Default Sales Type', 'Choose the default sales type.', 'select', 'Retail', ['Retail', 'Wholesale', 'Online']],
    ['Require Customer for Credit Sales', 'Require a customer to be selected for credit sales.', 'toggle', true],
  ],
  Inventory: [
    ['Allow Negative Stock', 'Allow sales when stock is below zero.', 'toggle', false],
    ['Enable Low Stock Alerts', 'Show alerts when products reach their reorder level.', 'toggle', true],
    ['Default Costing Method', 'Choose the inventory costing method.', 'select', 'Weighted Average', ['Weighted Average', 'FIFO']],
    ['Track Batch and Expiry Dates', 'Track batch numbers and product expiry dates.', 'toggle', false],
  ],
  POS: [
    ['Enable POS Quick Search', 'Search products quickly from the POS screen.', 'toggle', true],
    ['Ask for Customer at Checkout', 'Prompt staff to select a customer during checkout.', 'toggle', false],
    ['Default POS Receipt Copies', 'Number of receipt copies to print.', 'number', '1'],
    ['Show Product Images in POS', 'Display product images on the POS screen.', 'toggle', true],
  ],
  Reports: [
    ['Default Report Date Range', 'Select the default date range for reports.', 'select', 'This Month', ['Today', 'This Week', 'This Month', 'This Year']],
    ['Include Inactive Products', 'Include inactive products in report results.', 'toggle', false],
    ['Allow Report Export', 'Allow reports to be exported to a file.', 'toggle', true],
    ['Report Page Size', 'Number of rows shown on each report page.', 'number', '25'],
  ],
  'Tax & VAT': [
    ['Enable VAT', 'Enable VAT calculations on transactions.', 'toggle', true],
    ['Default VAT Rate', 'Standard VAT rate applied to taxable items.', 'select', '10%', ['0%', '5%', '10%']],
    ['VAT Registration Number', 'Business VAT registration number.', 'text', ''],
    ['Show VAT on Printed Invoice', 'Show VAT amounts on printed invoices.', 'toggle', true],
  ],
  Numbering: [
    ['Sales Invoice Prefix', 'Prefix used for sales invoice numbers.', 'text', 'SI'],
    ['Purchase Order Prefix', 'Prefix used for purchase order numbers.', 'text', 'PO'],
    ['Next Invoice Number', 'Next number assigned to a sales invoice.', 'number', '125'],
    ['Reset Numbering Each Year', 'Restart document numbering at the beginning of each year.', 'toggle', false],
  ],
  Printing: [
    ['Default Printer', 'Choose the default printer for documents.', 'select', 'System Default', ['System Default', 'Receipt Printer', 'A4 Printer']],
    ['Print Receipt After Sale', 'Print a receipt automatically after completing a sale.', 'toggle', true],
    ['Invoice Paper Size', 'Choose the paper size for invoices.', 'select', 'A4', ['A4', 'Letter', '80 mm']],
    ['Show Logo on Documents', 'Print the business logo on documents.', 'toggle', true],
  ],
  Notifications: [
    ['Enable Email Notifications', 'Send system notifications by email.', 'toggle', true],
    ['Enable Low Stock Notifications', 'Notify users when items are running low.', 'toggle', true],
    ['Daily Summary Email', 'Send a daily summary to administrators.', 'toggle', false],
    ['Notification Email Address', 'Email address used for system notices.', 'text', ''],
  ],
  Integrations: [
    ['Enable Accounting Integration', 'Sync transactions with connected accounting software.', 'toggle', false],
    ['Enable Payment Gateway', 'Allow payments through a connected payment gateway.', 'toggle', false],
    ['Enable API Access', 'Allow approved applications to connect through the API.', 'toggle', false],
  ],
  Security: [
    ['Require Strong Passwords', 'Require users to create strong passwords.', 'toggle', true],
    ['Session Timeout Minutes', 'Minutes before an inactive session expires.', 'number', '30'],
    ['Enable Two-Factor Authentication', 'Require a second verification step when signing in.', 'toggle', false],
  ],
}

const initialSettings: Setting[] = categories.flatMap(category => optionList[category].map(([name, description, kind, value, options]) => ({ id: `${category}-${name}`, category, name, description, kind, value, options })))
const icons: Record<Category, ReactNode> = {
  General: <Globe2 size={15}/>, Transactions: <ArrowLeftRight size={15}/>, Purchases: <ShoppingBag size={15}/>, Sales: <ReceiptText size={15}/>,
  Inventory: <Boxes size={15}/>, POS: <Monitor size={15}/>, Reports: <SlidersHorizontal size={15}/>, 'Tax & VAT': <Percent size={15}/>,
  Numbering: <Hash size={15}/>, Printing: <Printer size={15}/>, Notifications: <Bell size={15}/>, Integrations: <Plug size={15}/>, Security: <Shield size={15}/>,
}

export default function SettingsPage() {
  const [searchParams] = useSearchParams()
  const [settings, setSettings] = useState(initialSettings)
  const [query, setQuery] = useState('')
  const [category, setCategory] = useState<'All Settings' | Category>(() => categories.includes(searchParams.get('category') as Category) ? searchParams.get('category') as Category : 'All Settings')
  const [message, setMessage] = useState('All changes saved')
  useEffect(() => {
    const requested = searchParams.get('category') as Category | null
    setCategory(requested && categories.includes(requested) ? requested : 'All Settings')
  }, [searchParams])
  const filtered = useMemo(() => settings.filter(setting => (category === 'All Settings' || setting.category === category) && `${setting.name} ${setting.description} ${setting.category}`.toLowerCase().includes(query.toLowerCase())), [settings, category, query])
  const visible = filtered

  const updateSetting = (id: string, value: string | boolean) => {
    setSettings(current => current.map(setting => setting.id === id ? { ...setting, value } : setting))
    setMessage('Unsaved changes')
  }
  const selectCategory = (next: 'All Settings' | Category) => setCategory(next)
  const reset = () => { setSettings(initialSettings); setMessage('Settings restored to defaults') }

  return <main className="-m-8 min-h-full bg-[#f5f7fb] text-slate-800">
    <header className="flex flex-col justify-between gap-4 border-b border-slate-200 bg-white px-6 py-4 lg:flex-row lg:items-center lg:px-8">
      <div><p className="text-xs text-slate-500">Settings / System Settings</p><h1 className="mt-1 text-2xl font-bold tracking-tight">System Settings</h1><p className="mt-0.5 text-sm text-slate-500">Search and manage all application settings in one place</p></div>
      <div className="flex gap-2"><button type="button" onClick={reset} className="inline-flex h-8 items-center gap-1.5 rounded-lg border border-slate-300 bg-white px-2.5 text-[11px] font-medium text-slate-600 hover:bg-slate-50"><RotateCcw size={13}/>Reset to Default</button><button type="button" onClick={() => setMessage('All changes saved')} className="inline-flex h-8 items-center gap-1.5 rounded-lg bg-blue-600 px-2.5 text-[11px] font-semibold text-white hover:bg-blue-700"><Download size={13}/>Save Changes</button></div>
    </header>

    <div className="space-y-3 px-5 py-5 lg:px-8">
      <label className="flex h-11 items-center gap-3 rounded-lg border border-slate-200 bg-white px-3.5 text-slate-500"><Search size={18}/><input aria-label="Search settings" value={query} onChange={event => setQuery(event.target.value)} placeholder="Search settings by name, description or category..." className="w-full bg-transparent text-sm outline-none placeholder:text-slate-400"/></label>
      <div className="flex items-center justify-between gap-3 text-xs text-slate-500"><span>Try searching for purchase, discount, VAT, print, stock or report.</span><span className="shrink-0">{filtered.length} settings</span></div>
      <nav className="flex gap-1.5 overflow-x-auto pb-0.5">{(['All Settings', ...categories] as const).map(tab => <button type="button" key={tab} onClick={() => selectCategory(tab)} className={`h-8 shrink-0 rounded-lg border px-2.5 text-[11px] font-medium ${category === tab ? 'border-blue-200 bg-blue-50 text-blue-600' : 'border-slate-200 bg-white text-slate-500 hover:bg-slate-50'}`}>{tab}</button>)}</nav>

      <section className="overflow-hidden rounded-xl border border-slate-200 bg-white">
        <div className="flex items-center justify-between px-4 py-3"><h2 className="text-sm font-semibold">{category}</h2><span className="text-[11px] text-slate-500">{message}</span></div>
          <div className="overflow-x-auto"><table className="w-full min-w-[950px] text-left"><thead className="bg-slate-50 text-[11px] font-semibold text-slate-500"><tr>{['Category', 'Setting Option', 'Description', 'Value', 'Status'].map(item => <th key={item} className="px-3 py-2.5">{item}</th>)}</tr></thead><tbody className="divide-y divide-slate-100">{visible.map(setting => <tr key={setting.id} className="hover:bg-slate-50/50"><td className="whitespace-nowrap px-3 py-3"><span className={`mr-2 inline-flex align-middle ${setting.category === 'Transactions' ? 'text-violet-600' : setting.category === 'General' ? 'text-blue-600' : 'text-slate-500'}`}>{icons[setting.category]}</span><span className="text-xs text-slate-600">{setting.category}</span></td><td className="whitespace-nowrap px-3 py-3 text-xs font-medium text-slate-800">{setting.name}</td><td className="px-3 py-3 text-xs text-slate-500"><span className="mr-2 inline-flex align-middle text-slate-400" title={setting.description}><CircleHelp size={14}/></span>{setting.description}</td><td className="px-3 py-2.5">{setting.kind === 'toggle' ? <Toggle checked={Boolean(setting.value)} onChange={value => updateSetting(setting.id, value)}/> : setting.kind === 'select' ? <div className="relative max-w-[240px]"><select value={String(setting.value)} onChange={event => updateSetting(setting.id, event.target.value)} className="h-9 w-full appearance-none rounded-lg border border-slate-200 bg-white px-3 pr-8 text-xs text-slate-600 outline-none focus:border-blue-400">{(setting.options ?? []).map(option => <option key={option}>{option}</option>)}</select><ChevronDown size={13} className="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-slate-500"/></div> : <input type={setting.kind === 'number' ? 'number' : 'text'} value={String(setting.value)} onChange={event => updateSetting(setting.id, event.target.value)} className="h-9 w-full max-w-[240px] rounded-lg border border-slate-200 px-3 text-xs outline-none focus:border-blue-400"/>}</td><td className="px-3 py-3"><span className={`rounded-md px-2 py-1 text-[10px] font-medium ${setting.kind !== 'toggle' || setting.value ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-500'}`}>{setting.kind !== 'toggle' || setting.value ? 'Enabled' : 'Disabled'}</span></td></tr>)}{visible.length === 0 && <tr><td colSpan={5} className="px-4 py-10 text-center text-sm text-slate-500">No settings match your search.</td></tr>}</tbody></table></div>
        <footer className="border-t border-slate-100 px-4 py-2.5 text-[11px] text-slate-500">Showing all {filtered.length} settings</footer>
      </section>
    </div>
  </main>
}

function Toggle({ checked, onChange }: { checked: boolean; onChange: (value: boolean) => void }) {
  return <button type="button" role="switch" aria-checked={checked} onClick={() => onChange(!checked)} className={`relative h-5 w-9 rounded-full transition-colors ${checked ? 'bg-emerald-500' : 'bg-slate-200'}`}><span className={`absolute top-0.5 size-4 rounded-full bg-white shadow-sm transition-transform ${checked ? 'translate-x-[18px]' : 'translate-x-0.5'}`}/></button>
}
