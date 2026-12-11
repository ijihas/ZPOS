// Back-office shell with the single requested Transaction navigation group.
import { useState } from 'react'
import { ChevronDown, FileText, ArrowLeftRight, House, Boxes, ChartColumn, Wrench, Settings as SettingsIcon, UsersRound, Barcode, Truck, Tags, MapPin, Building2, GitBranch, Shield, CalendarDays } from 'lucide-react'
import { NavLink, Outlet, useLocation } from 'react-router'
import { UniversalSearchTrigger } from '@/shared/navigation/UniversalSearch'

export function AdminLayout() {
  return <AdminLayoutContent/>
}

function AdminLayoutContent() {
  const location = useLocation()
  const designerRoute = location.pathname === '/tools/invoice-settings'
  const inventorySettingsActive = location.pathname === '/settings' && new URLSearchParams(location.search).get('category') === 'Inventory'
  const [sidebarVisible, setSidebarVisible] = useState(true)
  const [masterExpanded, setMasterExpanded] = useState(true)
  const [transactionExpanded, setTransactionExpanded] = useState(true)
  const [salesExpanded, setSalesExpanded] = useState(true)
  const [purchaseExpanded, setPurchaseExpanded] = useState(true)
  const [inventoryTransactionExpanded, setInventoryTransactionExpanded] = useState(true)
  const [accountingTransactionExpanded, setAccountingTransactionExpanded] = useState(true)
  const [inventoryReportExpanded, setInventoryReportExpanded] = useState(true)
  const [accountingReportExpanded, setAccountingReportExpanded] = useState(true)
  const [settingsExpanded, setSettingsExpanded] = useState(true)
  const [toolsExpanded, setToolsExpanded] = useState(true)

  return (
    <div className="flex h-full bg-[#f7f9fc]">
      {sidebarVisible && !designerRoute && <aside className="flex min-h-0 w-60 shrink-0 flex-col overflow-y-auto border-r border-slate-200 bg-white px-3 pt-5 pb-10 print:hidden">
        <NavLink to="/" aria-label="BusinessHub home" className="mb-8 block px-3 text-lg font-bold tracking-tight text-slate-900 hover:opacity-80">Business<span className="text-brand-600">Hub</span></NavLink>
        <div className="mb-3 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium text-slate-600">
          <House size={18} />Dashboard
        </div>
        <button type="button" aria-expanded={masterExpanded} aria-controls="master-links" onClick={() => setMasterExpanded((expanded) => !expanded)} className="mb-1 flex w-full items-center justify-between rounded-lg px-3 py-2 text-sm font-semibold text-slate-800 hover:bg-slate-50">
          <span className="flex items-center gap-3"><Boxes size={18} className="text-slate-600" />Master</span>
          <ChevronDown size={15} className={`text-slate-500 transition-transform ${masterExpanded ? 'rotate-180' : ''}`} />
        </button>
        {masterExpanded && <div id="master-links" className="mb-1">
          <NavLink to="/masters/company" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <Building2 size={16} />Company
          </NavLink>
          <NavLink to="/masters/branch" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <GitBranch size={16} />Branch
          </NavLink>
          <NavLink to="/customers" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <UsersRound size={16} />Customer Master
          </NavLink>
          <NavLink to="/catalog" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <Boxes size={16} />Product Master
          </NavLink>
          <NavLink to="/masters/supplier" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <Truck size={16} />Supplier Master
          </NavLink>
          <NavLink to="/masters/category" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <Tags size={16} />Category
          </NavLink>
          <NavLink to="/masters/fiscal-year" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <CalendarDays size={16} />Fiscal Year
          </NavLink>
          <NavLink to="/masters/tax" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <FileText size={16} />Tax Master
          </NavLink>
          <NavLink to="/accounts" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <ChartColumn size={16} />Chart of Accounts
          </NavLink>
          <NavLink to="/masters/stock-location" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <MapPin size={16} />Stock Location
          </NavLink>
        </div>}
        <button type="button" aria-expanded={transactionExpanded} aria-controls="transaction-links" onClick={() => setTransactionExpanded((expanded) => !expanded)} className="mb-1 flex w-full items-center justify-between rounded-lg px-3 py-2 text-sm font-semibold text-slate-800 hover:bg-slate-50">
          <span className="flex items-center gap-3"><ArrowLeftRight size={18} className="text-slate-600" />Transaction</span>
          <ChevronDown size={15} className={`text-slate-500 transition-transform ${transactionExpanded ? 'rotate-180' : ''}`} />
        </button>
        {transactionExpanded && <div id="transaction-links" className="mb-1">
          <button type="button" aria-expanded={salesExpanded} aria-controls="sales-links" onClick={() => setSalesExpanded(expanded => !expanded)} className="mb-1 ms-6 flex w-[calc(100%-1.5rem)] items-center justify-between rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-600 hover:bg-slate-50 hover:text-slate-900">
            <span className="flex items-center gap-3"><FileText size={16} />Sales</span>
            <ChevronDown size={14} className={`text-slate-500 transition-transform ${salesExpanded ? 'rotate-180' : ''}`} />
          </button>
          {salesExpanded && <div id="sales-links">
            <NavLink to="/sales/documents/quotation" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Quotation
            </NavLink>
            <NavLink to="/sales/documents/sales-order" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Sales Order
            </NavLink>
            <NavLink to="/sales/documents/delivery-note" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Delivery Note
            </NavLink>
            <NavLink to="/sales/documents/delivery-note-return" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Delivery Note Return
            </NavLink>
            <NavLink to="/sales/invoices" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Sales Invoice
            </NavLink>
            <NavLink to="/sales/documents/sales-return" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Sales Return
            </NavLink>
          </div>}
          <button type="button" aria-expanded={purchaseExpanded} aria-controls="purchase-links" onClick={() => setPurchaseExpanded(expanded => !expanded)} className="mb-1 ms-6 flex w-[calc(100%-1.5rem)] items-center justify-between rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-600 hover:bg-slate-50 hover:text-slate-900">
            <span className="flex items-center gap-3"><FileText size={16} />Purchase</span>
            <ChevronDown size={14} className={`text-slate-500 transition-transform ${purchaseExpanded ? 'rotate-180' : ''}`} />
          </button>
          {purchaseExpanded && <div id="purchase-links">
            <NavLink to="/purchases/documents/purchase-order" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Purchase Order
            </NavLink>
            <NavLink to="/purchases/documents/delivery-note-receipt" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Delivery Note Receipt
            </NavLink>
            <NavLink to="/purchases/documents/delivery-note-receipt-return" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Delivery Note Receipt Return
            </NavLink>
            <NavLink to="/purchases/invoices" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Purchase Invoice
            </NavLink>
            <NavLink to="/purchases/documents/purchase-return" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Purchase Return
            </NavLink>
          </div>}
          <button type="button" aria-expanded={inventoryTransactionExpanded} aria-controls="inventory-transaction-links" onClick={() => setInventoryTransactionExpanded(expanded => !expanded)} className="mb-1 ms-6 flex w-[calc(100%-1.5rem)] items-center justify-between rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-600 hover:bg-slate-50 hover:text-slate-900">
            <span className="flex items-center gap-3"><Boxes size={16} />Inventory</span>
            <ChevronDown size={14} className={`text-slate-500 transition-transform ${inventoryTransactionExpanded ? 'rotate-180' : ''}`} />
          </button>
          {inventoryTransactionExpanded && <div id="inventory-transaction-links">
            <NavLink to="/inventory/documents/stock-transfer" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Stock Transfer
            </NavLink>
            <NavLink to="/inventory/documents/stock-adjustment" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Stock Adjustment
            </NavLink>
          </div>}
          <button type="button" aria-expanded={accountingTransactionExpanded} aria-controls="accounting-transaction-links" onClick={() => setAccountingTransactionExpanded(expanded => !expanded)} className="mb-1 ms-6 flex w-[calc(100%-1.5rem)] items-center justify-between rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-600 hover:bg-slate-50 hover:text-slate-900">
            <span className="flex items-center gap-3"><ChartColumn size={16} />Accounting</span>
            <ChevronDown size={14} className={`text-slate-500 transition-transform ${accountingTransactionExpanded ? 'rotate-180' : ''}`} />
          </button>
          {accountingTransactionExpanded && <div id="accounting-transaction-links">
            <NavLink to="/accounting/documents/journal" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Journal
            </NavLink>
            <NavLink to="/accounting/documents/contra" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Contra
            </NavLink>
            <NavLink to="/accounting/documents/debit-note" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Debit Note
            </NavLink>
            <NavLink to="/accounting/documents/credit-note" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Credit Note
            </NavLink>
            <NavLink to="/accounting/documents/receipt" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Receipt
            </NavLink>
            <NavLink to="/accounting/documents/payment" className={({ isActive }) => `ms-12 flex w-[calc(100%-3rem)] items-center gap-3 rounded-lg px-3 py-2 text-xs font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
              Payment
            </NavLink>
          </div>}
        </div>}
        <button type="button" aria-expanded={inventoryReportExpanded} aria-controls="inventory-report-links" onClick={() => setInventoryReportExpanded(expanded => !expanded)} className="mt-1 mb-1 flex w-full items-center justify-between rounded-lg px-3 py-2 text-sm font-semibold text-slate-800 hover:bg-slate-50">
          <span className="flex items-center gap-3"><ChartColumn size={18} className="text-slate-600"/>Inventory Report</span>
          <ChevronDown size={15} className={`text-slate-500 transition-transform ${inventoryReportExpanded ? 'rotate-180' : ''}`} />
        </button>
        {inventoryReportExpanded && <div id="inventory-report-links" className="mb-1">
          <NavLink to="/reports/sales" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <FileText size={16}/>Sales
          </NavLink>
          <button type="button" disabled title="Purchase reports are not available yet." className="ms-6 flex w-[calc(100%-1.5rem)] items-center gap-3 rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-400">
            Purchase<span className="ms-auto text-[9px] uppercase">Soon</span>
          </button>
          <button type="button" disabled title="Inventory reports are not available yet." className="ms-6 flex w-[calc(100%-1.5rem)] items-center gap-3 rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-400">
            Inventory<span className="ms-auto text-[9px] uppercase">Soon</span>
          </button>
          <button type="button" disabled title="Customer reports are not available yet." className="ms-6 flex w-[calc(100%-1.5rem)] items-center gap-3 rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-400">
            Customer<span className="ms-auto text-[9px] uppercase">Soon</span>
          </button>
          <button type="button" disabled title="Supplier reports are not available yet." className="ms-6 flex w-[calc(100%-1.5rem)] items-center gap-3 rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-400">
            Supplier<span className="ms-auto text-[9px] uppercase">Soon</span>
          </button>
        </div>}
        <button type="button" aria-expanded={accountingReportExpanded} aria-controls="accounting-report-links" onClick={() => setAccountingReportExpanded(expanded => !expanded)} className="mb-1 flex w-full items-center justify-between rounded-lg px-3 py-2 text-sm font-semibold text-slate-800 hover:bg-slate-50">
          <span className="flex items-center gap-3"><ChartColumn size={18} className="text-slate-600"/>Accounting Report</span>
          <ChevronDown size={15} className={`text-slate-500 transition-transform ${accountingReportExpanded ? 'rotate-180' : ''}`} />
        </button>
        {accountingReportExpanded && <div id="accounting-report-links" className="mb-1">
          <button type="button" disabled title="General Ledger report is not available yet." className="ms-6 flex w-[calc(100%-1.5rem)] items-center gap-3 rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-400">
            General Ledger<span className="ms-auto text-[9px] uppercase">Soon</span>
          </button>
          <button type="button" disabled title="Trial Balance report is not available yet." className="ms-6 flex w-[calc(100%-1.5rem)] items-center gap-3 rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-400">
            Trial Balance<span className="ms-auto text-[9px] uppercase">Soon</span>
          </button>
          <button type="button" disabled title="Profit and Loss report is not available yet." className="ms-6 flex w-[calc(100%-1.5rem)] items-center gap-3 rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-400">
            P&amp;L<span className="ms-auto text-[9px] uppercase">Soon</span>
          </button>
          <button type="button" disabled title="Balance Sheet report is not available yet." className="ms-6 flex w-[calc(100%-1.5rem)] items-center gap-3 rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-400">
            Balance Sheet<span className="ms-auto text-[9px] uppercase">Soon</span>
          </button>
        </div>}
        <button type="button" aria-expanded={toolsExpanded} aria-controls="tools-links" onClick={() => setToolsExpanded(expanded => !expanded)} className="mb-1 flex w-full items-center justify-between rounded-lg px-3 py-2 text-sm font-semibold text-slate-800 hover:bg-slate-50">
          <span className="flex items-center gap-3"><Wrench size={18} className="text-slate-600"/>Tools</span>
          <ChevronDown size={15} className={`text-slate-500 transition-transform ${toolsExpanded ? 'rotate-180' : ''}`} />
        </button>
        {toolsExpanded && <div id="tools-links" className="mb-1">
          <NavLink to="/tools/pos-invoice-settings" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}><Wrench size={16}/>POS Invoice Settings</NavLink>
          <NavLink to="/tools/invoice-settings" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}><FileText size={16}/>Invoice Settings</NavLink>
          <NavLink to="/tools/barcode-designer" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}><Barcode size={16}/>Print Barcode</NavLink>
          <NavLink to="/tools/voucher-series" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}><FileText size={16}/>Voucher Series Master</NavLink>
        </div>}
        <button type="button" aria-expanded={settingsExpanded} aria-controls="settings-links" onClick={() => setSettingsExpanded(expanded => !expanded)} className="mb-3 flex w-full items-center justify-between rounded-lg px-3 py-2 text-sm font-semibold text-slate-800 hover:bg-slate-50">
          <span className="flex items-center gap-3"><SettingsIcon size={18} className="text-slate-600"/>Settings</span>
          <ChevronDown size={15} className={`text-slate-500 transition-transform ${settingsExpanded ? 'rotate-180' : ''}`} />
        </button>
        {settingsExpanded && <div id="settings-links" className="mb-6">
          <NavLink to="/settings" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${isActive && !location.search ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            General Settings
          </NavLink>
          <NavLink to="/settings?category=Inventory" className={`ms-6 flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${inventorySettingsActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <Boxes size={16}/>Inventory Settings
          </NavLink>
          <button type="button" disabled title="User management is not available yet." className="ms-6 flex w-[calc(100%-1.5rem)] items-center gap-3 rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-400">
            <UsersRound size={16}/>Users<span className="ms-auto text-[9px] uppercase">Soon</span>
          </button>
          <button type="button" disabled title="Role management is not available yet." className="ms-6 flex w-[calc(100%-1.5rem)] items-center gap-3 rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-400">
            <Shield size={16}/>Roles<span className="ms-auto text-[9px] uppercase">Soon</span>
          </button>
        </div>}
      </aside>}
      <div className="flex min-w-0 flex-1 flex-col">
        <header className="z-20 flex h-14 shrink-0 items-center justify-between border-b border-slate-200 bg-white px-4 print:hidden">
          <UniversalSearchTrigger className="max-w-xl"/>
          <button type="button" onClick={() => setSidebarVisible(value => !value)} className="ml-3 text-xs text-slate-500 hover:text-slate-800">{sidebarVisible ? 'Hide menu' : 'Show menu'}</button>
        </header>
        <main className={`min-h-0 min-w-0 flex-1 overflow-y-auto bg-white print:p-0 ${designerRoute ? 'p-0' : 'p-8'}`}>
          <Outlet context={{ sidebarVisible, setSidebarVisible }} />
        </main>
      </div>
    </div>
  )
}
