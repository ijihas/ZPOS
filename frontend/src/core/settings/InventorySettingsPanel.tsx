import { useEffect, useMemo, useState } from 'react'
import { ChevronDown, History, Save, ShieldAlert } from 'lucide-react'
import { api, ApiError } from '@/shared/api/client'
import { Button } from '@/shared/ui'

type ValuationSettings = {
  method: 'Fifo' | 'MovingWeightedAverage'
  scope: 'Item' | 'ItemWarehouse'
  precision: number
  costCalculation: 'Automatic'
  revaluationMethod: 'Automatic' | 'ManualApproval'
}
type StockControlSettings = {
  enableNegativeStock: boolean
  allowBackdatedTransactions: boolean
  enableStockReservation: boolean
  enableMultiWarehouseStock: boolean
  enableBranchWiseStock: boolean
  enableAutomaticStockRevaluation: boolean
  requireWarehouseSelection: boolean
  requireStockApproval: boolean
}
type PurchaseCostSettings = {
  includeLandedCost: boolean
  includeFreightCharges: boolean
  includeHandlingCharges: boolean
  includeNonRecoverableTax: boolean
  excludeRecoverableVat: boolean
  enablePurchaseCostRevaluation: boolean
  enableAdditionalCostAllocation: boolean
  allocationMethod: 'Quantity' | 'Value' | 'Weight' | 'Volume' | 'Manual'
}
type ReturnAndAdjustmentSettings = {
  restoreSalesReturnAtOriginalCogs: boolean
  reversePurchaseReturnAtOriginalReceiptCost: boolean
  enablePartialReturns: boolean
  enableStockAdjustment: boolean
  requireApprovalForStockAdjustment: boolean
  requireReasonForStockAdjustment: boolean
  enableDamagedStockTracking: boolean
}
type BatchAndSerialSettings = {
  enableBatchTracking: boolean
  enableSerialNumberTracking: boolean
  enableExpiryDateTracking: boolean
  enableManufacturingDate: boolean
  enableWarrantyTracking: boolean
  requireBatchSelectionDuringSales: boolean
  preventExpiredStockSales: boolean
}
type StockTransactionSettings = {
  automaticStockLedgerPosting: boolean
  automaticInventoryAccounting: boolean
  requireStockReconciliation: boolean
  allowNegativeWarehouseBalance: boolean
  enableInterBranchStockTransfer: boolean
  enableInterWarehouseTransfer: boolean
  requireTransferApproval: boolean
  enableOpeningStockImport: boolean
}
type InventorySettingsValues = {
  valuation: ValuationSettings
  stockControl: StockControlSettings
  purchaseCosts: PurchaseCostSettings
  returnsAndAdjustments: ReturnAndAdjustmentSettings
  batchAndSerial: BatchAndSerialSettings
  transactions: StockTransactionSettings
}
type InventorySettingsResponse = {
  revision: number
  isConfigured: boolean
  updatedAt: string | null
  settings: InventorySettingsValues
}
type InventorySettingsAudit = {
  revision: number
  action: string
  changedByUserId: string | null
  createdAt: string
  before: InventorySettingsValues | null
  after: InventorySettingsValues
}
type ToggleField<T> = { key: keyof T; label: string; description: string }

const stockControlFields: ToggleField<StockControlSettings>[] = [
  { key: 'enableNegativeStock', label: 'Enable Negative Stock', description: 'Permit stock balances below zero.' },
  { key: 'allowBackdatedTransactions', label: 'Allow Backdated Stock Transactions', description: 'Permit inventory documents dated before today.' },
  { key: 'enableStockReservation', label: 'Enable Stock Reservation', description: 'Reserve available stock for orders.' },
  { key: 'enableMultiWarehouseStock', label: 'Enable Multi-Warehouse Stock', description: 'Maintain stock in more than one warehouse.' },
  { key: 'enableBranchWiseStock', label: 'Enable Branch-Wise Stock', description: 'Keep stock balances separate by branch.' },
  { key: 'enableAutomaticStockRevaluation', label: 'Enable Automatic Stock Revaluation', description: 'Recalculate inventory values automatically.' },
  { key: 'requireWarehouseSelection', label: 'Require Warehouse Selection', description: 'Require a warehouse on stock transactions.' },
  { key: 'requireStockApproval', label: 'Require Stock Approval', description: 'Require approval before stock documents are posted.' },
]
const purchaseCostFields: ToggleField<PurchaseCostSettings>[] = [
  { key: 'includeLandedCost', label: 'Include Landed Cost in Inventory Valuation', description: 'Add eligible extra costs to inventory value.' },
  { key: 'includeFreightCharges', label: 'Include Freight Charges', description: 'Include freight when allocating landed cost.' },
  { key: 'includeHandlingCharges', label: 'Include Handling Charges', description: 'Include handling when allocating landed cost.' },
  { key: 'includeNonRecoverableTax', label: 'Include Non-Recoverable Tax', description: 'Include non-recoverable purchase tax in cost.' },
  { key: 'excludeRecoverableVat', label: 'Exclude Recoverable VAT', description: 'Keep recoverable VAT out of inventory cost.' },
  { key: 'enablePurchaseCostRevaluation', label: 'Enable Purchase Cost Revaluation', description: 'Permit later purchase cost adjustments.' },
  { key: 'enableAdditionalCostAllocation', label: 'Enable Additional Cost Allocation', description: 'Allocate additional charges across receipt lines.' },
]
const returnFields: ToggleField<ReturnAndAdjustmentSettings>[] = [
  { key: 'restoreSalesReturnAtOriginalCogs', label: 'Restore Sales Return at Original COGS', description: 'Use the original issue cost when restoring a sales return.' },
  { key: 'reversePurchaseReturnAtOriginalReceiptCost', label: 'Reverse Purchase Return at Original Receipt Cost', description: 'Use the receipt cost for purchase returns.' },
  { key: 'enablePartialReturns', label: 'Enable Partial Returns', description: 'Allow return quantities below the original quantity.' },
  { key: 'enableStockAdjustment', label: 'Enable Stock Adjustment', description: 'Allow stock adjustment documents.' },
  { key: 'requireApprovalForStockAdjustment', label: 'Require Approval for Stock Adjustment', description: 'Require approval before adjustments are posted.' },
  { key: 'requireReasonForStockAdjustment', label: 'Require Reason for Stock Adjustment', description: 'Require an explanation for every adjustment.' },
  { key: 'enableDamagedStockTracking', label: 'Enable Damaged Stock Tracking', description: 'Track damaged inventory separately.' },
]
const batchFields: ToggleField<BatchAndSerialSettings>[] = [
  { key: 'enableBatchTracking', label: 'Enable Batch Tracking', description: 'Track stock by batch or lot.' },
  { key: 'enableSerialNumberTracking', label: 'Enable Serial Number Tracking', description: 'Track individually serialized items.' },
  { key: 'enableExpiryDateTracking', label: 'Enable Expiry Date Tracking', description: 'Store expiry dates for tracked stock.' },
  { key: 'enableManufacturingDate', label: 'Enable Manufacturing Date', description: 'Store manufacturing dates for tracked stock.' },
  { key: 'enableWarrantyTracking', label: 'Enable Warranty Tracking', description: 'Store warranty information for tracked items.' },
  { key: 'requireBatchSelectionDuringSales', label: 'Require Batch Selection During Sales', description: 'Require a batch when selling batch-tracked items.' },
  { key: 'preventExpiredStockSales', label: 'Prevent Expired Stock Sales', description: 'Block sales of expired batches.' },
]
const transactionFields: ToggleField<StockTransactionSettings>[] = [
  { key: 'automaticStockLedgerPosting', label: 'Automatic Stock Ledger Posting', description: 'Post stock movements to the inventory ledger automatically.' },
  { key: 'automaticInventoryAccounting', label: 'Automatic Inventory Accounting', description: 'Post inventory accounting entries automatically.' },
  { key: 'requireStockReconciliation', label: 'Require Stock Reconciliation', description: 'Require reconciliation before closing stock periods.' },
  { key: 'allowNegativeWarehouseBalance', label: 'Allow Negative Warehouse Balance', description: 'Permit a warehouse to go below zero when negative stock is enabled.' },
  { key: 'enableInterBranchStockTransfer', label: 'Enable Inter-Branch Stock Transfer', description: 'Allow stock movement between branches.' },
  { key: 'enableInterWarehouseTransfer', label: 'Enable Inter-Warehouse Transfer', description: 'Allow stock movement between warehouses.' },
  { key: 'requireTransferApproval', label: 'Require Transfer Approval', description: 'Require approval before transfers are posted.' },
  { key: 'enableOpeningStockImport', label: 'Enable Opening Stock Import', description: 'Allow initial stock quantities to be imported.' },
]

const sectionStyle = 'overflow-hidden rounded-xl border border-slate-200 bg-white'
const fieldStyle = 'h-9 w-full rounded-lg border border-slate-200 bg-white px-3 text-sm text-slate-700 outline-none focus:border-blue-400 focus:ring-2 focus:ring-blue-100'

export default function InventorySettingsPanel() {
  const [response, setResponse] = useState<InventorySettingsResponse | null>(null)
  const [draft, setDraft] = useState<InventorySettingsValues | null>(null)
  const [history, setHistory] = useState<InventorySettingsAudit[]>([])
  const [openSections, setOpenSections] = useState<Record<string, boolean>>({
    valuation: true, stockControl: true, purchaseCosts: true, returnsAndAdjustments: true, batchAndSerial: true, transactions: true, history: false,
  })
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const dirty = useMemo(() => !!response && !!draft && JSON.stringify(response.settings) !== JSON.stringify(draft), [response, draft])

  useEffect(() => {
    let active = true
    api.get<InventorySettingsResponse>('/inventory/settings').then(async settings => {
      if (!active) return
      setResponse(settings)
      setDraft(settings.settings)
      setError('')
      try {
        setHistory(await api.get<InventorySettingsAudit[]>('/inventory/settings/audit'))
      } catch (reason) {
        if (active) setError(`Settings loaded, but change history could not be loaded: ${errorMessage(reason)}`)
      }
    }).catch(reason => {
      if (active) setError(errorMessage(reason))
    }).finally(() => {
      if (active) setLoading(false)
    })
    return () => { active = false }
  }, [])

  const toggleSection = (section: string) => setOpenSections(current => ({ ...current, [section]: !current[section] }))
  const updateValuation = (patch: Partial<ValuationSettings>) => { setNotice(''); setDraft(current => current ? ({ ...current, valuation: { ...current.valuation, ...patch } }) : current) }
  const updateStockControl = (patch: Partial<StockControlSettings>) => { setNotice(''); setDraft(current => current ? ({ ...current, stockControl: { ...current.stockControl, ...patch } }) : current) }
  const updatePurchaseCosts = (patch: Partial<PurchaseCostSettings>) => { setNotice(''); setDraft(current => current ? ({ ...current, purchaseCosts: { ...current.purchaseCosts, ...patch } }) : current) }
  const updateReturns = (patch: Partial<ReturnAndAdjustmentSettings>) => { setNotice(''); setDraft(current => current ? ({ ...current, returnsAndAdjustments: { ...current.returnsAndAdjustments, ...patch } }) : current) }
  const updateBatchAndSerial = (patch: Partial<BatchAndSerialSettings>) => { setNotice(''); setDraft(current => current ? ({ ...current, batchAndSerial: { ...current.batchAndSerial, ...patch } }) : current) }
  const updateTransactions = (patch: Partial<StockTransactionSettings>) => { setNotice(''); setDraft(current => current ? ({ ...current, transactions: { ...current.transactions, ...patch } }) : current) }

  const save = async () => {
    if (!response || !draft || saving) return
    setSaving(true)
    setError('')
    setNotice('')
    try {
      const saved = await api.put<InventorySettingsResponse>('/inventory/settings', { revision: response.revision, settings: draft })
      setResponse(saved)
      setDraft(saved.settings)
      setNotice('Inventory settings saved for this company.')
      try {
        setHistory(await api.get<InventorySettingsAudit[]>('/inventory/settings/audit'))
      } catch (reason) {
        setError(`Settings were saved, but change history could not be refreshed: ${errorMessage(reason)}`)
      }
    } catch (reason) {
      setError(errorMessage(reason))
    } finally {
      setSaving(false)
    }
  }

  const reset = () => {
    if (response) {
      setDraft(response.settings)
      setNotice('')
      setError('')
    }
  }

  if (loading) return <div className="rounded-xl border border-slate-200 bg-white p-8 text-sm text-slate-500">Loading company inventory settings…</div>

  return <div className="space-y-4">
    {error && <div role="alert" className="rounded-lg border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-800">{error}</div>}
    {notice && <div role="status" className="rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">{notice}</div>}
    <div className="flex flex-wrap items-start justify-between gap-3 rounded-xl border border-blue-200 bg-blue-50 px-4 py-3">
      <div className="flex gap-2.5 text-sm text-blue-900">
        <ShieldAlert className="mt-0.5 shrink-0" size={17}/>
        <div><p className="font-semibold">Company-level settings</p><p className="mt-0.5 text-xs leading-5 text-blue-800">These values are stored and audited, but inventory transaction enforcement is not connected yet. Branch overrides are not enabled.</p></div>
      </div>
      <div className="flex gap-2">
        <Button variant="outline" size="sm" onClick={reset} disabled={!dirty || saving}>Discard</Button>
        <Button size="sm" onClick={() => void save()} disabled={!dirty || saving || !response || !draft}>
          <Save size={14}/>{saving ? 'Saving…' : 'Save Settings'}
        </Button>
      </div>
    </div>
    {response && draft && (response.settings.valuation.method !== draft.valuation.method || response.settings.valuation.scope !== draft.valuation.scope) && <div role="alert" className="rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-xs leading-5 text-amber-900">Changing valuation method or scope can change inventory valuation. This settings-only phase records the selection but does not migrate or reconcile historical stock.</div>}
    {!response?.isConfigured && <p className="text-xs text-slate-500">Initial values are provided by the server and will be persisted when you save.</p>}

    {draft && <>
      <SettingsSection title="A · Stock Valuation Settings" description="Choose the company’s default valuation configuration." open={openSections.valuation} onToggle={() => toggleSection('valuation')}>
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
          <SelectField label="Default Stock Valuation Method" description="FIFO or Moving Weighted Average." value={draft.valuation.method} options={[['Fifo', 'FIFO'], ['MovingWeightedAverage', 'Moving Weighted Average']]} onChange={value => updateValuation({ method: value as ValuationSettings['method'] })}/>
          <SelectField label="Valuation Scope" description="Choose item-level or item-and-warehouse valuation." value={draft.valuation.scope} options={[['Item', 'Item'], ['ItemWarehouse', 'Item + Warehouse']]} onChange={value => updateValuation({ scope: value as ValuationSettings['scope'] })}/>
          <label className="space-y-1.5"><span className="block text-xs font-medium text-slate-700">Stock Valuation Precision</span><input aria-label="Stock Valuation Precision" className={fieldStyle} type="number" min={0} max={6} value={draft.valuation.precision} onChange={event => updateValuation({ precision: Number(event.target.value) })}/><span className="block text-[11px] leading-4 text-slate-500">Decimal places from 0 to 6.</span></label>
          <ReadOnlyField label="Cost Calculation" value="Automatic" description="Cost calculation mode; other modes are not available."/>
          <SelectField label="Revaluation Method" description="Automatic revaluation or manual approval." value={draft.valuation.revaluationMethod} options={[['Automatic', 'Automatic'], ['ManualApproval', 'Manual approval']]} onChange={value => updateValuation({ revaluationMethod: value as ValuationSettings['revaluationMethod'] })}/>
        </div>
      </SettingsSection>

      <SettingsSection title="B · Stock Control Settings" description="Company stock policies and transaction controls." open={openSections.stockControl} onToggle={() => toggleSection('stockControl')}>
        <ToggleGrid fields={stockControlFields} values={draft.stockControl} onChange={(key, checked) => updateStockControl({ [key]: checked })}/>
      </SettingsSection>

      <SettingsSection title="C · Purchase and Cost Settings" description="Control which costs are eligible for inventory valuation." open={openSections.purchaseCosts} onToggle={() => toggleSection('purchaseCosts')}>
        <ToggleGrid fields={purchaseCostFields} values={draft.purchaseCosts} onChange={(key, checked) => updatePurchaseCosts({ [key]: checked })}/>
        <div className="mt-4 max-w-sm">
          <SelectField label="Additional Cost Allocation Method" description="Allocation basis for eligible extra purchase costs." value={draft.purchaseCosts.allocationMethod} options={ [['Quantity', 'Quantity'], ['Value', 'Value'], ['Weight', 'Weight'], ['Volume', 'Volume'], ['Manual', 'Manual Allocation']] } onChange={value => updatePurchaseCosts({ allocationMethod: value as PurchaseCostSettings['allocationMethod'] })}/>
        </div>
      </SettingsSection>

      <SettingsSection title="D · Returns and Adjustments" description="Configure return valuation preferences and adjustment approvals." open={openSections.returnsAndAdjustments} onToggle={() => toggleSection('returnsAndAdjustments')}>
        <ToggleGrid fields={returnFields} values={draft.returnsAndAdjustments} onChange={(key, checked) => updateReturns({ [key]: checked })}/>
      </SettingsSection>

      <SettingsSection title="E · Batch and Serial Settings" description="Configure tracking preferences for eligible items." open={openSections.batchAndSerial} onToggle={() => toggleSection('batchAndSerial')}>
        <ToggleGrid fields={batchFields} values={draft.batchAndSerial} onChange={(key, checked) => updateBatchAndSerial({ [key]: checked })}/>
      </SettingsSection>

      <SettingsSection title="F · Stock Transaction Settings" description="Configure inventory posting and transfer preferences." open={openSections.transactions} onToggle={() => toggleSection('transactions')}>
        <ToggleGrid fields={transactionFields} values={draft.transactions} onChange={(key, checked) => updateTransactions({ [key]: checked })}/>
      </SettingsSection>
    </>}

    <SettingsSection title="Settings Change History" description="Most recent saved company-level changes." icon={<History size={15}/>} open={openSections.history} onToggle={() => toggleSection('history')}>
      {history.length === 0
        ? <p className="text-sm text-slate-500">No settings changes have been saved.</p>
        : <div className="space-y-2">{history.map(item => <details key={item.revision} className="rounded-lg border border-slate-200 p-3">
          <summary className="cursor-pointer text-sm font-medium text-slate-700">Revision {item.revision} · {item.action} · {new Date(item.createdAt).toLocaleString()}</summary>
          <div className="mt-3 grid gap-3 lg:grid-cols-2">
            <Snapshot title="Before" value={item.before}/>
            <Snapshot title="After" value={item.after}/>
          </div>
        </details>)}</div>}
    </SettingsSection>
  </div>
}

function SettingsSection({ title, description, children, open, onToggle, icon }: { title: string; description: string; children: React.ReactNode; open: boolean; onToggle: () => void; icon?: React.ReactNode }) {
  return <section className={sectionStyle}>
    <button type="button" aria-expanded={open} onClick={onToggle} className="flex w-full items-center justify-between gap-3 px-4 py-3.5 text-left hover:bg-slate-50">
      <span className="min-w-0"><span className="flex items-center gap-2 text-sm font-semibold text-slate-800">{icon}{title}</span><span className="mt-1 block text-xs text-slate-500">{description}</span></span>
      <ChevronDown size={16} className={`shrink-0 text-slate-500 transition-transform ${open ? 'rotate-180' : ''}`}/>
    </button>
    {open && <div className="border-t border-slate-100 p-4">{children}</div>}
  </section>
}

function ToggleGrid<T extends object>({ fields, values, onChange }: { fields: ToggleField<T>[]; values: T; onChange: (key: keyof T, checked: boolean) => void }) {
  return <div className="grid gap-1 md:grid-cols-2">
    {fields.map(field => <label key={String(field.key)} className="flex cursor-pointer items-start justify-between gap-4 rounded-lg p-3 hover:bg-slate-50">
      <span><span className="block text-xs font-medium text-slate-700">{field.label}</span><span className="mt-1 block text-[11px] leading-4 text-slate-500">{field.description}</span></span>
      <input type="checkbox" checked={Boolean(values[field.key])} onChange={event => onChange(field.key, event.target.checked)} className="mt-0.5 size-4 shrink-0 accent-blue-600"/>
    </label>)}
  </div>
}

function SelectField({ label, description, value, options, onChange }: { label: string; description: string; value: string; options: [string, string][]; onChange: (value: string) => void }) {
  return <label className="space-y-1.5"><span className="block text-xs font-medium text-slate-700">{label}</span>
    <select className={fieldStyle} value={value} onChange={event => onChange(event.target.value)}>{options.map(([optionValue, optionLabel]) => <option key={optionValue} value={optionValue}>{optionLabel}</option>)}</select>
    <span className="block text-[11px] leading-4 text-slate-500">{description}</span>
  </label>
}

function ReadOnlyField({ label, value, description }: { label: string; value: string; description: string }) {
  return <div className="space-y-1.5"><span className="block text-xs font-medium text-slate-700">{label}</span><div className={`${fieldStyle} flex items-center bg-slate-50`}>{value}</div><span className="block text-[11px] leading-4 text-slate-500">{description}</span></div>
}

function Snapshot({ title, value }: { title: string; value: InventorySettingsValues | null }) {
  return <div className="min-w-0"><p className="mb-1 text-[11px] font-semibold uppercase tracking-wide text-slate-500">{title}</p><pre className="max-h-64 overflow-auto rounded-md bg-slate-50 p-2 text-[10px] leading-4 text-slate-600">{value ? JSON.stringify(value, null, 2) : 'No previous settings'}</pre></div>
}

function errorMessage(error: unknown) {
  if (error instanceof ApiError) {
    if (typeof error.body === 'object' && error.body !== null) {
      const body = error.body as Record<string, unknown>
      if (typeof body.message === 'string') return body.message
      if (typeof body.title === 'string' && typeof body.detail === 'string') return `${body.title}: ${body.detail}`
      if (typeof body.errors === 'object' && body.errors !== null) {
        const messages = Object.values(body.errors as Record<string, unknown>).flatMap(value => Array.isArray(value) ? value.filter((item): item is string => typeof item === 'string') : [])
        if (messages.length > 0) return messages.join(' ')
      }
    }
    return error.message
  }
  if (error instanceof Error) return error.message
  return 'The inventory settings request failed.'
}
