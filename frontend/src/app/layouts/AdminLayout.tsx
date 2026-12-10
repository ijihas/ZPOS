// Back-office shell with the single requested Transaction navigation group.
import { useState } from 'react'
import { ChevronDown, FileText, ArrowLeftRight, House, Boxes, ChartColumn, Wrench, Settings as SettingsIcon, UsersRound, Barcode } from 'lucide-react'
import { NavLink, Outlet, useLocation } from 'react-router'

export function AdminLayout() {
  const location = useLocation()
  const [sidebarVisible, setSidebarVisible] = useState(true)
  const [masterExpanded, setMasterExpanded] = useState(true)
  const [transactionExpanded, setTransactionExpanded] = useState(true)
  const [inventoryReportExpanded, setInventoryReportExpanded] = useState(true)
  const [toolsExpanded, setToolsExpanded] = useState(false)

  return (
    <div className="flex h-full bg-[#f7f9fc]">
      {sidebarVisible && <aside className="flex w-60 shrink-0 flex-col border-r border-slate-200 bg-white px-3 py-5 print:hidden">
        <div className="mb-8 px-3 text-lg font-bold tracking-tight text-slate-900">Business<span className="text-brand-600">Hub</span></div>
        <NavLink to="/" onClick={() => setSidebarVisible(true)} className={({ isActive }) => `mb-3 flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
          <House size={18} />Dashboard
        </NavLink>
        <button type="button" aria-expanded={masterExpanded} aria-controls="master-links" onClick={() => setMasterExpanded((expanded) => !expanded)} className="mb-1 flex w-full items-center justify-between rounded-lg px-3 py-2 text-sm font-semibold text-slate-800 hover:bg-slate-50">
          <span className="flex items-center gap-3"><Boxes size={18} className="text-slate-600" />Master</span>
          <ChevronDown size={15} className={`text-slate-500 transition-transform ${masterExpanded ? 'rotate-180' : ''}`} />
        </button>
        {masterExpanded && <div id="master-links" className="mb-2">
          <NavLink to="/customers" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <UsersRound size={16} />Customer Master
          </NavLink>
          <NavLink to="/catalog" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <Boxes size={16} />Product Master
          </NavLink>
        </div>}
        <button type="button" aria-expanded={transactionExpanded} aria-controls="transaction-links" onClick={() => setTransactionExpanded((expanded) => !expanded)} className="mb-1 flex w-full items-center justify-between rounded-lg px-3 py-2 text-sm font-semibold text-slate-800 hover:bg-slate-50">
          <span className="flex items-center gap-3"><ArrowLeftRight size={18} className="text-slate-600" />Transaction</span>
          <ChevronDown size={15} className={`text-slate-500 transition-transform ${transactionExpanded ? 'rotate-180' : ''}`} />
        </button>
        {transactionExpanded && <div id="transaction-links" className="mb-2">
          <NavLink to="/sales/invoices" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <FileText size={16} />Sales Invoice
          </NavLink>
          <NavLink to="/purchases/invoices" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <FileText size={16} />Purchase Invoice
          </NavLink>
        </div>}
        <button type="button" aria-expanded={inventoryReportExpanded} aria-controls="inventory-report-links" onClick={() => setInventoryReportExpanded(expanded => !expanded)} className="mt-2 mb-1 flex w-full items-center justify-between rounded-lg px-3 py-2.5 text-sm font-semibold text-slate-800 hover:bg-slate-50">
          <span className="flex items-center gap-3"><ChartColumn size={18} className="text-slate-600"/>Inventory Report</span>
          <ChevronDown size={15} className={`text-slate-500 transition-transform ${inventoryReportExpanded ? 'rotate-180' : ''}`} />
        </button>
        {inventoryReportExpanded && <div id="inventory-report-links" className="mb-2">
          <NavLink to="/reports/sales" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
            <FileText size={16}/>Sales Report
          </NavLink>
        </div>}
        <NavLink to="/accounts" className={({ isActive }) => `flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
          <ChartColumn size={18} />Accounting Report
        </NavLink>
        <button type="button" aria-expanded={toolsExpanded} aria-controls="tools-links" onClick={() => setToolsExpanded(expanded => !expanded)} className="mb-1 flex w-full items-center justify-between rounded-lg px-3 py-2.5 text-sm font-semibold text-slate-800 hover:bg-slate-50">
          <span className="flex items-center gap-3"><Wrench size={18} className="text-slate-600"/>Tools</span>
          <ChevronDown size={15} className={`text-slate-500 transition-transform ${toolsExpanded ? 'rotate-180' : ''}`} />
        </button>
        {toolsExpanded && <div id="tools-links" className="mb-2">
          <NavLink to="/pos" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}><Wrench size={16}/>POS Invoice Settings</NavLink>
          <NavLink to="/tools/invoice-settings" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}><FileText size={16}/>Invoice Settings</NavLink>
          <NavLink to="/tools/barcode-designer" className={({ isActive }) => `ms-6 flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors ${isActive ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}><Barcode size={16}/>Barcode Designer</NavLink>
        </div>}
        <NavLink to="/settings" className={({ isActive }) => `flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors ${isActive && !location.search ? 'bg-blue-100 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`}>
          <SettingsIcon size={18} />Settings
        </NavLink>
      </aside>}
      <main className="min-w-0 flex-1 overflow-y-auto bg-white p-8 print:p-0">
        <Outlet context={{ sidebarVisible, setSidebarVisible }} />
      </main>
    </div>
  )
}
