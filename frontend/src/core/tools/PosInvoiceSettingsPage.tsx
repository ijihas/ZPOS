import { useEffect, useMemo, useRef, useState, type CSSProperties, type PointerEvent as ReactPointerEvent } from 'react'
import { DndContext, PointerSensor, useDraggable, useDroppable, useSensor, useSensors, type DragEndEvent } from '@dnd-kit/core'
import JsBarcode from 'jsbarcode'
import QRCode from 'qrcode'
import { AlignCenter, AlignLeft, AlignRight, Bold, Check, ChevronDown, Copy, Download, FilePlus2, GripVertical, Image as ImageIcon, Italic, Minus, Plus, Printer, Redo2, Save, Search, Share2, Trash2, Underline, Undo2, Upload, X } from 'lucide-react'
import { api, ApiError, getAuthToken } from '@/shared/api/client'

type Paper = '58mm' | '80mm' | 'Custom'
type ElementKind = 'text' | 'itemTable' | 'barcode' | 'qr' | 'line' | 'rect' | 'image'
type ThermalElement = { id: string; field: string; label: string; kind: ElementKind; x: number; y: number; width: number; height: number; visible: boolean; locked: boolean; fontSize: number; fontFamily: string; bold: boolean; italic: boolean; underline: boolean; color: string; align: 'left' | 'center' | 'right'; background: string; border: boolean; borderColor: string; borderStyle: 'solid' | 'dashed' | 'dotted'; borderWidth: number; lineHeight: number; letterSpacing: number; padding: number; barcodeFormat: string; value: string }
type ThermalTemplate = { id: string; name: string; type: string; paper: Paper; customWidth: number; heightMm: number; elements: ThermalElement[]; isDefault: boolean }
type FieldItem = { key: string; label: string; kind?: ElementKind }
type FieldGroup = { name: string; fields: FieldItem[] }
type ApiThermalTemplate = { id: string; name: string; templateType: string; paperWidthMm: number; layoutJson: string; version: number; isDefault: boolean; status: string }

const STORAGE_KEY = 'businesshub.thermalDesigner.templates.v1'
const PAPER_WIDTH: Record<Exclude<Paper, 'Custom'>, number> = { '58mm': 58, '80mm': 80 }
const uid = () => globalThis.crypto?.randomUUID?.() ?? `thermal-${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
const FIELD_GROUPS: FieldGroup[] = [
  { name: 'Company Information', fields: [{ key: 'company_logo', label: 'Company Logo', kind: 'image' }, { key: 'company_name', label: 'Company Name' }, { key: 'company_address', label: 'Address' }, { key: 'company_phone', label: 'Phone' }, { key: 'company_email', label: 'Email' }, { key: 'cr_number', label: 'CR Number' }, { key: 'vat_number', label: 'VAT Number' }] },
  { name: 'Invoice Information', fields: [{ key: 'invoice_title', label: 'Invoice Title' }, { key: 'invoice_number', label: 'Invoice Number' }, { key: 'print_date', label: 'Print Date' }, { key: 'print_time', label: 'Print Time' }, { key: 'pos_counter', label: 'POS / Counter' }, { key: 'cashier', label: 'Cashier / User' }, { key: 'customer_reference', label: 'Customer Reference' }] },
  { name: 'Customer Information', fields: [{ key: 'customer_name', label: 'Customer Name' }, { key: 'customer_vat', label: 'Customer VAT Number' }, { key: 'customer_address', label: 'Customer Address' }, { key: 'customer_phone', label: 'Customer Phone' }, { key: 'customer_email', label: 'Customer Email' }] },
  { name: 'Items & Amounts', fields: [{ key: 'item_code', label: 'Item Code' }, { key: 'item_barcode', label: 'Barcode', kind: 'barcode' }, { key: 'item_name', label: 'Item Name' }, { key: 'item_description', label: 'Description' }, { key: 'quantity', label: 'Quantity' }, { key: 'uom', label: 'UOM' }, { key: 'rate', label: 'Rate' }, { key: 'item_discount', label: 'Discount' }, { key: 'item_vat', label: 'VAT' }, { key: 'item_amount', label: 'Amount' }, { key: 'items', label: 'Invoice Items', kind: 'itemTable' }] },
  { name: 'Tax & Totals', fields: [{ key: 'subtotal', label: 'Subtotal' }, { key: 'discount', label: 'Discount' }, { key: 'taxable_amount', label: 'Taxable Amount' }, { key: 'vat_amount', label: 'VAT Amount' }, { key: 'grand_total', label: 'Grand Total' }, { key: 'amount_words', label: 'Amount in Words' }] },
  { name: 'Payment Information', fields: [{ key: 'payment_method', label: 'Payment Method' }, { key: 'cash_received', label: 'Cash Received' }, { key: 'card_amount', label: 'Card Amount' }, { key: 'credit_amount', label: 'Credit Amount' }, { key: 'change', label: 'Change' }, { key: 'balance_due', label: 'Balance Due' }] },
  { name: 'Other', fields: [{ key: 'qr_code', label: 'QR Code', kind: 'qr' }, { key: 'barcode', label: 'Barcode', kind: 'barcode' }, { key: 'remark', label: 'Remark' }, { key: 'footer', label: 'Footer Message' }, { key: 'thank_you', label: 'Thank You Message' }, { key: 'signature', label: 'Customer Signature' }] },
]
const PREVIEW: Record<string, string> = {
  company_name: 'Zylo Business W.L.L.', company_address: 'Muharraq, Kingdom of Bahrain', company_phone: '+973 3999 1234',
  company_email: 'info@zylosolution.com', cr_number: 'CR: 123456-1', vat_number: 'VAT: 210012345600002',
  invoice_title: 'TAX INVOICE', invoice_number: 'SI-0002456', print_date: '09-Dec-2026', print_time: '19:15',
  pos_counter: 'Counter 1', cashier: 'Ijihas', customer_name: 'Walk-in Customer', customer_vat: 'VAT: —',
  customer_address: 'Manama, Bahrain', customer_phone: '+973 3333 1234', customer_email: 'customer@example.com',
  customer_reference: 'Reference: —', item_code: 'IP-100', item_barcode: '6291000001012', item_name: 'iPhone Charger',
  item_description: 'USB-C Fast Charger', quantity: '2', uom: 'pcs', rate: '5.000', item_discount: '0.000',
  item_vat: '10%', item_amount: '10.000', subtotal: '10.000', discount: '-0.500', taxable_amount: '9.500',
  vat_amount: '0.950', grand_total: '10.450', amount_words: 'Ten dinars and 450 fils',
  payment_method: 'Cash', cash_received: '10.450', card_amount: '0.000', credit_amount: '0.000',
  change: '0.000', balance_due: '0.000', remark: 'Items once sold will not be returned or exchanged.',
  footer: 'Visit us again.', thank_you: 'Thank you for your purchase!', signature: 'Customer Signature',
}
const SAMPLE_ROWS = [
  { code: 'IP-100', name: 'iPhone Charger', qty: 1, rate: '5.000', discount: '0.000', amount: '5.000' },
  { code: 'CB-220', name: 'USB Cable (Type-C)', qty: 2, rate: '2.500', discount: '0.000', amount: '5.000' },
]
const initialElement = (field: FieldItem, x: number, y: number, width = 64, height = 6): ThermalElement => ({
  id: uid(), field: field.key, label: field.label, kind: field.kind ?? 'text', x, y, width, height, visible: true, locked: false,
  fontSize: 10, fontFamily: 'Inter', bold: ['company_name', 'invoice_title', 'grand_total', 'thank_you'].includes(field.key),
  italic: false, underline: false, color: '#111827', align: 'center', background: 'transparent', border: false,
  borderColor: '#111827', borderStyle: 'solid', borderWidth: 0.3, lineHeight: 1.15, letterSpacing: 0, padding: 0,
  barcodeFormat: 'CODE128', value: `{{${field.key}}}`,
})
const fieldByKey = (key: string) => FIELD_GROUPS.flatMap(group => group.fields).find(field => field.key === key) ?? { key, label: key.replaceAll('_', ' ') }
function starterElements(type: string): ThermalElement[] {
  const wanted = [
    ['company_name', 0, 3, 70, 7], ['company_address', 0, 11, 70, 5], ['company_phone', 0, 16, 70, 5],
    ['cr_number', 0, 21, 34, 5], ['vat_number', 35, 21, 35, 5], ['invoice_title', 0, 29, 70, 8],
    ['invoice_number', 0, 39, 34, 5], ['print_date', 36, 39, 34, 5], ['cashier', 0, 44, 34, 5],
    ['pos_counter', 36, 44, 34, 5], ['items', 0, 53, 70, 42], ['subtotal', 0, 98, 70, 5],
    ['discount', 0, 103, 70, 5], ['taxable_amount', 0, 108, 70, 5], ['vat_amount', 0, 113, 70, 5],
    ['grand_total', 0, 119, 70, 8], ['payment_method', 0, 131, 70, 5], ['change', 0, 136, 70, 5],
    ['qr_code', 3, 145, 18, 18], ['barcode', 25, 148, 42, 12], ['remark', 0, 166, 70, 7],
    ['thank_you', 0, 175, 70, 7], ['footer', 0, 182, 70, 5],
  ] as const
  const paperWidth = type === 'Retail Invoice' ? 58 : 80
  return wanted.map(([key, x, y, width, height]) => {
    const item = initialElement(fieldByKey(key), x, y, Math.min(width, paperWidth), height)
    if (key === 'items') item.kind = 'itemTable'
    if (key === 'qr_code') item.kind = 'qr'
    if (key === 'barcode') item.kind = 'barcode'
    if (type === 'Kitchen KOT' && ['grand_total', 'vat_amount', 'discount', 'taxable_amount', 'payment_method', 'change'].includes(key)) item.visible = false
    return item
  })
}
const makeTemplate = (name: string, type: string, paper: Paper = name.includes('58mm') ? '58mm' : '80mm'): ThermalTemplate => ({
  id: uid(), name, type, paper, customWidth: paper === '58mm' ? 58 : 80, heightMm: 195,
  elements: starterElements(type), isDefault: name === 'POS Invoice - 80mm',
})
function readTemplates(): ThermalTemplate[] {
  try {
    const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null') as ThermalTemplate[] | null
    if (Array.isArray(saved) && saved.length) return saved
  } catch { /* Invalid saved settings are replaced with the starter layouts. */ }
  return [
    makeTemplate('POS Invoice - 80mm', 'POS Invoice'), makeTemplate('Restaurant Bill - 80mm', 'Restaurant Bill'),
    makeTemplate('Retail Invoice - 58mm', 'Retail Invoice', '58mm'), makeTemplate('Kitchen KOT - 80mm', 'Kitchen KOT'),
    makeTemplate('Delivery Invoice - 80mm', 'Delivery Invoice'),
  ]
}
function mapApiTemplate(item: ApiThermalTemplate): ThermalTemplate {
  const layout = JSON.parse(item.layoutJson) as ThermalTemplate
  const paper: Paper = item.paperWidthMm === 58 ? '58mm' : item.paperWidthMm === 80 ? '80mm' : 'Custom'
  return { ...layout, id: item.id, name: item.name, type: item.templateType, paper, customWidth: item.paperWidthMm, isDefault: item.isDefault }
}
const button = 'inline-flex items-center justify-center gap-1.5 rounded-md border border-slate-200 bg-white px-2.5 py-1.5 text-xs font-medium text-slate-700 shadow-sm hover:border-blue-300 hover:text-blue-700 disabled:opacity-40'
const primary = 'inline-flex items-center justify-center gap-1.5 rounded-md border border-blue-600 bg-blue-600 px-2.5 py-1.5 text-xs font-semibold text-white shadow-sm hover:bg-blue-700'
const input = 'h-8 w-full min-w-0 rounded-md border border-slate-200 bg-white px-2 text-xs outline-none focus:border-blue-400 focus:ring-2 focus:ring-blue-100'

function DragField({ field }: { field: FieldItem }) {
  const { attributes, listeners, setNodeRef } = useDraggable({ id: `field:${field.key}`, data: { kind: 'field', fieldKey: field.key } })
  return <button ref={setNodeRef} {...attributes} {...listeners} type="button" className="cursor-grab text-slate-400" aria-label={`Drag ${field.label} to receipt`}><GripVertical size={13}/></button>
}

function BarcodePreview({ value, format, height }: { value: string; format: string; height: number }) {
  const ref = useRef<SVGSVGElement>(null)
  useEffect(() => {
    if (!ref.current) return
    try { JsBarcode(ref.current, value, { format, displayValue: true, height: Math.max(20, height * 3.78), margin: 0, fontSize: 10 }) }
    catch { JsBarcode(ref.current, value, { format: 'CODE128', displayValue: true, height: Math.max(20, height * 3.78), margin: 0, fontSize: 10 }) }
  }, [format, height, value])
  return <svg ref={ref} className="h-full max-w-full" />
}

function QrPreview({ value }: { value: string }) {
  const [src, setSrc] = useState('')
  useEffect(() => { let active = true; QRCode.toDataURL(value, { margin: 1, width: 120, errorCorrectionLevel: 'M' }).then(data => { if (active) setSrc(data) }).catch(error => console.error('Unable to render receipt QR code', error)); return () => { active = false } }, [value])
  return src ? <img src={src} alt="Invoice QR code" className="h-full w-full object-contain"/> : null
}

function ReceiptElement({ element, scale, selected, onSelect, onResize }: { element: ThermalElement; scale: number; selected: boolean; onSelect: () => void; onResize: (event: ReactPointerEvent<HTMLButtonElement>) => void }) {
  const { attributes, listeners, setNodeRef, transform, isDragging } = useDraggable({ id: element.id, disabled: element.locked, data: { kind: 'element', elementId: element.id } })
  const px = scale
  const style: CSSProperties = {
    position: 'absolute', left: element.x * px, top: element.y * px, width: element.width * px, height: element.height * px,
    transform: `${transform ? `translate3d(${transform.x}px, ${transform.y}px, 0) ` : ''}rotate(0deg)`,
    opacity: isDragging ? 0.5 : element.visible ? 1 : 0.32, zIndex: selected ? 5 : 1,
    fontFamily: element.fontFamily, fontSize: `${element.fontSize * 96 / 72 * (px / (96 / 25.4))}px`,
    fontWeight: element.bold ? 700 : 400, fontStyle: element.italic ? 'italic' : 'normal',
    textDecoration: element.underline ? 'underline' : 'none', color: element.color, textAlign: element.align,
    lineHeight: element.lineHeight, letterSpacing: `${element.letterSpacing}px`,
    background: element.background === 'transparent' ? undefined : element.background,
    border: element.border ? `${element.borderWidth * px}px ${element.borderStyle} ${element.borderColor}` : undefined,
    padding: element.padding * px, cursor: element.locked ? 'default' : 'grab', overflow: 'hidden',
  }
  const text = PREVIEW[element.field] ?? element.value.replace(/\{\{[^}]+\}\}/g, PREVIEW[element.field] ?? element.label)
  const content = element.kind === 'itemTable' ? <div className="h-full w-full overflow-hidden text-left" style={{ fontSize: `${Math.max(7, element.fontSize * 0.85)}px` }}>
    <div className="grid grid-cols-[8%_minmax(0,1fr)_10%_17%_17%] border-y border-dashed border-slate-500 py-1 font-bold"><span>#</span><span>Item</span><span>Qty</span><span>Rate</span><span>Amount</span></div>
    {SAMPLE_ROWS.map((row, i) => <div key={row.code} className="grid grid-cols-[8%_minmax(0,1fr)_10%_17%_17%] border-b border-dotted border-slate-300 py-1 leading-tight"><span>{i + 1}</span><span className="truncate">{row.name}</span><span>{row.qty}</span><span>{row.rate}</span><span>{row.amount}</span></div>)}
  </div> : element.kind === 'barcode' ? <BarcodePreview value={element.value.replace(/\{\{[^}]+\}\}/g, PREVIEW[element.field] ?? 'SI-0002456')} format={element.barcodeFormat} height={element.height} /> : element.kind === 'qr' ? <QrPreview value={PREVIEW[element.field] ?? 'https://businesshub.example/invoice/SI-0002456'} /> : element.kind === 'image' ? <div className="flex h-full items-center justify-center text-slate-400"><ImageIcon size={14}/>{element.label}</div> : element.kind === 'line' ? <div className="w-full border-t border-slate-500"/> : element.kind === 'rect' ? null : text
  return <div ref={setNodeRef} {...attributes} {...listeners} onClick={event => { event.stopPropagation(); onSelect() }} style={style} className={`select-none ${selected ? 'outline outline-2 outline-blue-500 outline-offset-1' : 'hover:outline hover:outline-1 hover:outline-blue-300'}`}>{content}{selected && <button type="button" aria-label="Resize element" onPointerDown={onResize} className="absolute -bottom-1 -right-1 size-2.5 cursor-nwse-resize border border-blue-700 bg-white"/>}</div>
}

export default function PosInvoiceSettingsPage() {
  const [templates, setTemplates] = useState<ThermalTemplate[]>(readTemplates)
  const [activeId, setActiveId] = useState('')
  const template = templates.find(item => item.id === activeId) ?? templates[0]
  const [selectedId, setSelectedId] = useState<string | null>(template?.elements[0]?.id ?? null)
  const [groupsOpen, setGroupsOpen] = useState<Record<string, boolean>>(() => Object.fromEntries(FIELD_GROUPS.map(group => [group.name, true])))
  const [search, setSearch] = useState('')
  const [zoom, setZoom] = useState(0.85)
  const [showGrid, setShowGrid] = useState(true)
  const [snap, setSnap] = useState(true)
  const [notice, setNotice] = useState('')
  const [modal, setModal] = useState<'custom' | 'remark' | 'footer' | 'save-as' | 'share' | 'templates' | null>(null)
  const [customName, setCustomName] = useState('')
  const [renameId, setRenameId] = useState('')
  const [customSource, setCustomSource] = useState('')
  const [customType, setCustomType] = useState<ElementKind>('text')
  const [customText, setCustomText] = useState('Custom text')
  const [leftTab, setLeftTab] = useState<'Fields' | 'Elements'>('Fields')
  const [history, setHistory] = useState<ThermalTemplate[][]>([])
  const [future, setFuture] = useState<ThermalTemplate[][]>([])
  const canvasRef = useRef<HTMLDivElement>(null)
  const resizeRef = useRef<{ id: string; x: number; y: number; w: number; h: number } | null>(null)
  const fileRef = useRef<HTMLInputElement>(null)
  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 4 } }))
  const { setNodeRef, isOver } = useDroppable({ id: 'receipt-canvas' })
  const selected = template?.elements.find(item => item.id === selectedId) ?? null
  const widthMm = template?.paper === 'Custom' ? template.customWidth : PAPER_WIDTH[template?.paper ?? '80mm']
  const scale = 96 / 25.4 * zoom
  const canvasWidth = widthMm * scale
  const canvasHeight = (template?.heightMm ?? 195) * scale
  const filteredGroups = useMemo(() => FIELD_GROUPS.map(group => ({ ...group, fields: group.fields.filter(field => field.label.toLowerCase().includes(search.toLowerCase())) })).filter(group => group.fields.length), [search])

  useEffect(() => {
    if (!activeId && templates[0]) {
      setActiveId(templates[0].id)
      setSelectedId(templates[0].elements[0]?.id ?? null)
    }
  }, [activeId, templates])
  useEffect(() => {
    if (!getAuthToken()) return
    let active = true
    api.get<ApiThermalTemplate[]>('/orders/thermal-templates').then(records => {
      if (!active || records.length === 0) return
      const loaded = records.map(mapApiTemplate)
      setTemplates(loaded)
      const defaultTemplate = loaded.find(item => item.isDefault) ?? loaded[0]
      setActiveId(defaultTemplate.id)
      setSelectedId(defaultTemplate.elements[0]?.id ?? null)
    }).catch(error => {
      if (active) setNotice(`Could not load company templates from the server${error instanceof ApiError ? ` (HTTP ${error.status})` : ''}. Local templates remain available.`)
    })
    return () => { active = false }
  }, [])
  const commit = (next: ThermalTemplate[]) => { setHistory(items => [...items.slice(-39), templates]); setFuture([]); setTemplates(next) }
  const updateTemplate = (patch: Partial<ThermalTemplate>) => commit(templates.map(item => item.id === template.id ? { ...item, ...patch } : item))
  const updateElement = (id: string, patch: Partial<ThermalElement>) => updateTemplate({ elements: template.elements.map(item => item.id === id ? { ...item, ...patch } : item) })
  const addField = (field: FieldItem, x = 5, y = 5) => {
    const element = initialElement(field, x, y, field.kind === 'itemTable' ? widthMm - 10 : field.kind === 'qr' ? 18 : field.kind === 'barcode' ? widthMm - 16 : widthMm - 10, field.kind === 'itemTable' ? 42 : field.kind === 'qr' ? 18 : field.kind === 'barcode' ? 14 : 6)
    commit(templates.map(item => item.id === template.id ? { ...item, elements: [...item.elements, element] } : item))
    setSelectedId(element.id)
  }
  const handleDragEnd = (event: DragEndEvent) => {
    if (event.over?.id !== 'receipt-canvas' || !canvasRef.current) return
    const rect = canvasRef.current.getBoundingClientRect()
    const translated = event.active.rect.current.translated
    if (!translated) return
    const x = Math.max(0, (translated.left + translated.width / 2 - rect.left) / scale)
    const y = Math.max(0, (translated.top + translated.height / 2 - rect.top) / scale)
    const data = event.active.data.current as { kind?: string; fieldKey?: string; elementId?: string } | undefined
    if (data?.kind === 'field' && data.fieldKey) addField(fieldByKey(data.fieldKey), snap ? Math.round(x) : x, snap ? Math.round(y) : y)
    else if (data?.elementId) updateElement(data.elementId, { x: Math.max(0, snap ? Math.round(x - (template.elements.find(item => item.id === data.elementId)?.width ?? 0) / 2) : x), y: Math.max(0, snap ? Math.round(y - (template.elements.find(item => item.id === data.elementId)?.height ?? 0) / 2) : y) })
  }
  const toggleGlobal = (field: FieldItem, visible: boolean) => {
    const existing = template.elements.filter(item => item.field === field.key)
    if (existing.length) updateTemplate({ elements: template.elements.map(item => item.field === field.key ? { ...item, visible } : item) })
    else if (visible) addField(field)
  }
  const deleteSelected = () => { if (!selected) return; updateTemplate({ elements: template.elements.filter(item => item.id !== selected.id) }); setSelectedId(null) }
  const duplicateSelected = () => { if (!selected) return; const copy = { ...selected, id: uid(), x: selected.x + 2, y: selected.y + 2 }; updateTemplate({ elements: [...template.elements, copy] }); setSelectedId(copy.id) }
  const undo = () => { if (!history.length) return; setFuture(items => [templates, ...items]); setTemplates(history[history.length - 1]); setHistory(items => items.slice(0, -1)) }
  const redo = () => { if (!future.length) return; setHistory(items => [...items, templates]); setTemplates(future[0]); setFuture(items => items.slice(1)) }
  const save = async () => {
    try { localStorage.setItem(STORAGE_KEY, JSON.stringify(templates)) }
    catch { setNotice('Could not save thermal templates: browser storage is full.'); return }
    if (!getAuthToken()) { setNotice('Thermal templates saved on this device. Sign in with a company to sync them.'); return }
    try {
      for (const item of templates) {
        await api.put(`/orders/thermal-templates/${item.id}`, {
          name: item.name, templateType: item.type, paperWidthMm: item.paper === 'Custom' ? item.customWidth : PAPER_WIDTH[item.paper],
          layoutJson: JSON.stringify(item), version: 1, isDefault: item.isDefault, status: 'Active',
        })
      }
      setNotice('Thermal templates saved to this company.')
    } catch (error) {
      setNotice(`Saved locally, but server sync failed${error instanceof ApiError ? ` (HTTP ${error.status})` : ''}.`)
    }
  }
  const saveAs = () => {
    if (!customName.trim()) return
    const copy = { ...template, id: uid(), name: customName.trim(), isDefault: false, elements: template.elements.map(item => ({ ...item, id: uid() })) }
    commit([...templates, copy]); setActiveId(copy.id); setSelectedId(copy.elements[0]?.id ?? null); setCustomName(''); setModal(null)
  }
  const renameTemplate = () => { const name = customName.trim(); if (!name) return; commit(templates.map(item => item.id === renameId ? { ...item, name } : item)); setCustomName(''); setModal(null) }
  const addCustom = () => {
    if (!customName.trim()) return
    const field = { key: customSource.trim() || `custom_${uid().slice(0, 8)}`, label: customName.trim(), kind: customType }
    const element = initialElement(field, 5, template.heightMm - 18, widthMm - 10, customType === 'qr' ? 18 : customType === 'barcode' ? 14 : 6)
    if (customType === 'text') element.value = customText
    commit(templates.map(item => item.id === template.id ? { ...item, elements: [...item.elements, element] } : item))
    setSelectedId(element.id); setCustomName(''); setCustomSource(''); setModal(null)
  }
  const newTemplate = () => { const next = makeTemplate(customName.trim() || 'New Thermal Template', 'POS Invoice'); next.paper = '80mm'; next.elements = []; commit([...templates, next]); setActiveId(next.id); setSelectedId(null); setCustomName(''); setModal(null) }
  const deleteTemplate = (id: string) => {
    if (templates.length <= 1) { setNotice('Keep at least one thermal template.'); return }
    const next = templates.filter(item => item.id !== id)
    if (templates.find(item => item.id === id)?.isDefault) next[0].isDefault = true
    commit(next)
    if (getAuthToken()) api.delete(`/orders/thermal-templates/${id}`).then(() => setNotice('Template deleted from this company.')).catch(error => setNotice(`Deleted locally, but server delete failed${error instanceof ApiError ? ` (HTTP ${error.status})` : ''}.`))
    if (activeId === id) { setActiveId(next[0].id); setSelectedId(next[0].elements[0]?.id ?? null) }
  }
  const setDefault = (id: string) => commit(templates.map(item => ({ ...item, isDefault: item.id === id })))
  const exportTemplate = () => {
    const link = document.createElement('a'); link.href = URL.createObjectURL(new Blob([JSON.stringify(template, null, 2)], { type: 'application/json' }))
    link.download = `${template.name.toLowerCase().replace(/[^a-z0-9]+/g, '-')}.json`; link.click(); URL.revokeObjectURL(link.href)
  }
  const importTemplate = async (file?: File) => {
    if (!file) return
    try {
      const parsed = JSON.parse(await file.text()) as ThermalTemplate
      if (!parsed.name || !Array.isArray(parsed.elements) || !parsed.paper) throw new Error('Invalid template file')
      const imported = { ...parsed, id: uid(), isDefault: false, elements: parsed.elements.map(item => ({ ...item, id: uid() })) }
      commit([...templates, imported]); setActiveId(imported.id); setSelectedId(imported.elements[0]?.id ?? null); setNotice('Thermal template imported.')
    } catch { setNotice('Could not import: select a valid thermal template JSON file.') }
    if (fileRef.current) fileRef.current.value = ''
  }
  const share = async () => { try { await navigator.clipboard.writeText(JSON.stringify(template, null, 2)); setNotice('Thermal template copied to clipboard.') } catch { setNotice('Clipboard access is unavailable in this browser.') } setModal(null) }
  const resizeStart = (event: ReactPointerEvent<HTMLButtonElement>) => {
    event.stopPropagation()
    if (!selected) return
    resizeRef.current = { id: selected.id, x: event.clientX, y: event.clientY, w: selected.width, h: selected.height }
  }
  useEffect(() => {
    const move = (event: PointerEvent) => { const current = resizeRef.current; if (!current) return; updateElement(current.id, { width: Math.max(8, current.w + (event.clientX - current.x) / scale), height: Math.max(5, current.h + (event.clientY - current.y) / scale) }) }
    const up = () => { resizeRef.current = null }
    window.addEventListener('pointermove', move); window.addEventListener('pointerup', up)
    return () => { window.removeEventListener('pointermove', move); window.removeEventListener('pointerup', up) }
  }, [scale, template, templates])
  const onPrint = () => window.print()
  const applyRemarkFooter = () => {
    const field = modal === 'remark' ? 'remark' : 'footer'
    const item = template.elements.find(el => el.field === field)
    if (item) updateElement(item.id, { value: item.value === `{{${field}}}` ? customText : customText, visible: true })
    else {
      const el = initialElement(fieldByKey(field), 0, template.heightMm - (field === 'footer' ? 8 : 20), widthMm, 7)
      el.value = customText
      commit(templates.map(current => current.id === template.id ? { ...current, elements: [...current.elements, el] } : current))
      setSelectedId(el.id)
    }
    setCustomText(''); setModal(null)
  }
  const startRename = (item: ThermalTemplate) => { setRenameId(item.id); setCustomName(item.name); setModal('save-as') }

  return <DndContext sensors={sensors} onDragEnd={handleDragEnd}>
    <div className="flex h-full min-h-[calc(100vh-56px)] flex-col bg-[#f5f7fb] text-slate-900">
      <header className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-200 bg-white px-3 py-2 print:hidden">
        <div><p className="text-[10px] text-slate-500">Settings <span className="px-1">›</span> Printing <span className="px-1">›</span> Thermal Invoice Designer</p><h1 className="text-lg font-bold">Thermal Invoice Designer</h1><p className="text-[11px] text-slate-500">Design and manage POS, restaurant and retail thermal receipts.</p></div>
        <div className="flex flex-wrap items-center gap-1.5"><button className={button} title="Choose invoice template" onClick={() => { setSearch(''); setModal('templates') }}><FilePlus2 size={13}/>{template.name}<ChevronDown size={13}/></button><label className="text-[10px] font-semibold text-slate-500">Paper Size<select className={`${input} mt-0.5 w-32`} value={template.paper} onChange={event => updateTemplate({ paper: event.target.value as Paper })}><option>58mm</option><option>80mm</option><option>Custom</option></select></label>{template.paper === 'Custom' && <label className="text-[10px]">Width (mm)<input className={`${input} w-20`} type="number" min="40" max="120" value={template.customWidth} onChange={event => updateTemplate({ customWidth: Math.max(40, Number(event.target.value)) })}/></label>}<button className={button} onClick={() => setModal('share')}><Share2 size={13}/>Share</button><button className={button} onClick={onPrint}><Printer size={13}/>Test Print</button><button className={button} onClick={() => { setRenameId(''); setCustomName(''); setModal('save-as') }}><FilePlus2 size={13}/>Save As</button><button className={primary} onClick={save}><Save size={13}/>Save</button></div>
      </header>
      <div className="grid min-h-0 flex-1 grid-cols-1 gap-2 p-2 xl:grid-cols-[225px_minmax(300px,1fr)_260px] lg:grid-cols-[210px_minmax(260px,1fr)_235px]">
        <aside className="flex min-h-[320px] flex-col overflow-hidden rounded-lg border border-slate-200 bg-white shadow-sm">
          <div className="grid grid-cols-2 border-b border-slate-100"><button className={`${leftTab === 'Fields' ? 'border-b-2 border-blue-600 font-semibold text-blue-700' : 'text-slate-500'} py-2 text-xs`} onClick={() => setLeftTab('Fields')}>Fields</button><button className={`${leftTab === 'Elements' ? 'border-b-2 border-blue-600 font-semibold text-blue-700' : 'text-slate-500'} py-2 text-xs`} onClick={() => setLeftTab('Elements')}>Elements</button></div>
          <label className="relative m-2"><Search size={12} className="absolute left-2 top-2 text-slate-400"/><input className={`${input} pl-7`} placeholder="Search fields..." value={search} onChange={event => setSearch(event.target.value)}/></label>
          <div className="mb-1 flex gap-1 px-2"><button className={button} onClick={() => setGroupsOpen(Object.fromEntries(FIELD_GROUPS.map(group => [group.name, true])))}>Expand All</button><button className={button} onClick={() => setGroupsOpen(Object.fromEntries(FIELD_GROUPS.map(group => [group.name, false])))}>Collapse All</button></div>
          <div className="min-h-0 flex-1 overflow-y-auto px-2 pb-2">{leftTab === 'Fields' ? <>{filteredGroups.map(group => <section key={group.name} className="border-b border-slate-100 py-1"><button className="flex w-full items-center justify-between py-1 text-left text-[10px] font-bold" onClick={() => setGroupsOpen(current => ({ ...current, [group.name]: !current[group.name] }))}>{group.name}<ChevronDown size={12} className={groupsOpen[group.name] ? '' : '-rotate-90'}/></button>{groupsOpen[group.name] && group.fields.map(field => { const enabled = template.elements.some(el => el.field === field.key && el.visible); return <div key={field.key} className="group flex items-center gap-1 py-[3px] text-[9px]"><DragField field={field}/><input aria-label={`Enable ${field.label}`} type="checkbox" checked={enabled} onChange={event => toggleGlobal(field, event.target.checked)} className="accent-blue-600"/><button className="min-w-0 flex-1 truncate text-left" onClick={() => { const found = template.elements.find(el => el.field === field.key); if (found) setSelectedId(found.id); else addField(field) }}>{field.label}</button></div> })}</section>)}
            <button className={`${button} mt-2 w-full`} onClick={() => { setCustomName(''); setCustomSource(''); setCustomText('Custom text'); setModal('custom') }}><Plus size={12}/>Add Custom Field</button>
            <div className="mt-2 grid gap-1 border-t border-slate-100 pt-2"><button className={button} onClick={() => { setModal('remark'); setCustomText(PREVIEW.remark) }}>Edit Remark</button><button className={button} onClick={() => { setModal('footer'); setCustomText(PREVIEW.thank_you) }}>Edit Footer</button></div></> : <div className="grid gap-1 py-1">{([['text','Static Text'],['itemTable','Item Table'],['line','Divider'],['rect','Rectangle'],['image','Image'],['barcode','Barcode'],['qr','QR Code']] as Array<[ElementKind,string]>).map(([kind,label]) => <button key={kind} className={`${button} justify-start`} onClick={() => addField({ key: `custom_${kind}_${uid().slice(0, 5)}`, label, kind })}><Plus size={12}/>{label}</button>)}</div>}
          </div>
        </aside>
        <main className="flex min-h-[460px] min-w-0 flex-col overflow-hidden rounded-lg border border-slate-200 bg-white shadow-sm">
          <div className="flex flex-wrap items-center justify-between gap-1 border-b border-slate-200 px-2 py-1.5"><div className="flex items-center gap-1"><button className={button} title="Undo" disabled={!history.length} onClick={undo}><Undo2 size={13}/></button><button className={button} title="Redo" disabled={!future.length} onClick={redo}><Redo2 size={13}/></button><button className={button} title="Duplicate" disabled={!selected} onClick={duplicateSelected}><Copy size={12}/></button><button className={`${button} text-red-600`} title="Delete" disabled={!selected} onClick={deleteSelected}><Trash2 size={12}/></button><button className={button} onClick={() => setZoom(value => Math.max(0.5, value - 0.1))}><Minus size={12}/></button><span className="w-9 text-center text-[10px]">{Math.round(zoom * 100)}%</span><button className={button} onClick={() => setZoom(value => Math.min(1.3, value + 0.1))}><Plus size={12}/></button><button className={button} title="Fit receipt" onClick={() => setZoom(Math.min(1, (window.innerHeight - 250) / ((template.heightMm * 96) / 25.4)))}>Fit</button></div><div className="flex items-center gap-2 text-[10px] text-slate-500"><span>{widthMm} × {template.heightMm}mm</span><label className="flex items-center gap-1">Grid<input type="checkbox" checked={showGrid} onChange={event => setShowGrid(event.target.checked)}/></label><label className="flex items-center gap-1">Snap<input type="checkbox" checked={snap} onChange={event => setSnap(event.target.checked)}/></label></div></div>
          <div className="min-h-0 flex-1 overflow-auto bg-slate-100 p-3"><div className="mx-auto" style={{ width: canvasWidth + 26 }}><div className="mb-1 flex justify-between pl-6 text-[8px] text-slate-500" style={{ width: canvasWidth }}>{Array.from({ length: 5 }, (_, i) => <span key={i}>{Math.round(widthMm * i / 4)}mm</span>)}</div><div className="flex"><div className="mr-1 flex flex-col justify-between py-1 text-[8px] text-slate-500" style={{ height: canvasHeight }}>{Array.from({ length: 8 }, (_, i) => <span key={i}>{Math.round(template.heightMm * i / 7)}</span>)}</div>
            <div ref={node => { setNodeRef(node); canvasRef.current = node }} onClick={() => setSelectedId(null)} className={`relative overflow-hidden bg-white shadow-lg ring-1 ring-slate-300 ${isOver ? 'ring-2 ring-blue-500' : ''}`} style={{ width: canvasWidth, height: canvasHeight, backgroundImage: showGrid ? 'linear-gradient(#edf0f5 1px, transparent 1px),linear-gradient(90deg,#edf0f5 1px,transparent 1px)' : undefined, backgroundSize: `${5 * scale}px ${5 * scale}px` }}>
              <div className="absolute inset-x-0 top-0 border-b border-dashed border-slate-300 text-center text-[8px] text-slate-400">Tear line</div>
              {template.elements.filter(item => item.visible || selectedId === item.id).map(item => <ReceiptElement key={item.id} element={item} scale={scale} selected={selectedId === item.id} onSelect={() => setSelectedId(item.id)} onResize={resizeStart}/>)}
            </div></div></div></div>
          <div className="flex items-center justify-center gap-2 border-t border-slate-200 p-1.5 text-xs"><button className={button} onClick={undo}><Undo2 size={13}/></button><button className={button} onClick={redo}><Redo2 size={13}/></button><span>Receipt canvas · variable length</span></div>
        </main>
        <aside className="flex min-h-[320px] flex-col overflow-hidden rounded-lg border border-slate-200 bg-white shadow-sm">
          <div className="grid grid-cols-2 border-b border-slate-100"><button className="border-b-2 border-blue-600 py-2 text-xs font-semibold text-blue-700">Properties</button><button className="py-2 text-xs text-slate-500" onClick={() => setShowGrid(value => !value)}>Page Setup</button></div>
          <div className="min-h-0 flex-1 overflow-y-auto p-2">{selected ? <div className="space-y-2">
            <label className="block text-[10px] text-slate-500">Selected Element<select className={`${input} mt-1`} value={selected.id} onChange={event => setSelectedId(event.target.value)}>{template.elements.map(item => <option key={item.id} value={item.id}>{item.label}</option>)}</select></label>
            <details open className="rounded border border-slate-100"><summary className="cursor-pointer bg-slate-50 px-2 py-1.5 text-[10px] font-bold">Field Properties</summary><div className="space-y-2 p-2"><label className="block text-[10px]">Field Name<input className={`${input} mt-1`} value={selected.label} onChange={event => updateElement(selected.id, { label: event.target.value })}/></label><label className="block text-[10px]">Data Source<input className={`${input} mt-1`} value={selected.field} onChange={event => updateElement(selected.id, { field: event.target.value })}/></label><label className="block text-[10px]">Value / Static Text<input className={`${input} mt-1`} value={selected.value} onChange={event => updateElement(selected.id, { value: event.target.value })}/></label><div className="flex items-center justify-between text-[10px]">Visible<input type="checkbox" checked={selected.visible} onChange={event => updateElement(selected.id, { visible: event.target.checked })}/></div><div className="flex items-center justify-between text-[10px]">Lock Position<input type="checkbox" checked={selected.locked} onChange={event => updateElement(selected.id, { locked: event.target.checked })}/></div></div></details>
            <details open className="rounded border border-slate-100"><summary className="cursor-pointer bg-slate-50 px-2 py-1.5 text-[10px] font-bold">Font & Alignment</summary><div className="space-y-2 p-2"><div className="grid grid-cols-2 gap-1"><select className={input} value={selected.fontFamily} onChange={event => updateElement(selected.id, { fontFamily: event.target.value })}><option>Inter</option><option>Arial</option><option>Tahoma</option><option>Georgia</option></select><input className={input} aria-label="Font size" type="number" min="6" max="48" value={selected.fontSize} onChange={event => updateElement(selected.id, { fontSize: Number(event.target.value) })}/></div><div className="flex gap-1"><button className={`${button} ${selected.bold ? 'bg-blue-50 text-blue-700' : ''}`} onClick={() => updateElement(selected.id, { bold: !selected.bold })}><Bold size={12}/></button><button className={button} onClick={() => updateElement(selected.id, { italic: !selected.italic })}><Italic size={12}/></button><button className={button} onClick={() => updateElement(selected.id, { underline: !selected.underline })}><Underline size={12}/></button><input className="h-7 w-8" aria-label="Font color" type="color" value={selected.color} onChange={event => updateElement(selected.id, { color: event.target.value })}/></div><div className="flex gap-1">{([['left', AlignLeft], ['center', AlignCenter], ['right', AlignRight]] as const).map(([align, Icon]) => <button key={align} className={`${button} ${selected.align === align ? 'bg-blue-50 text-blue-700' : ''}`} onClick={() => updateElement(selected.id, { align })}><Icon size={12}/></button>)}</div></div></details>
            <details className="rounded border border-slate-100"><summary className="cursor-pointer bg-slate-50 px-2 py-1.5 text-[10px] font-bold">Position & Size (mm)</summary><div className="grid grid-cols-2 gap-1 p-2">{(['x', 'y', 'width', 'height'] as const).map(key => <label key={key} className="text-[10px] capitalize">{key}<input className={`${input} mt-1`} type="number" step="0.5" value={selected[key]} onChange={event => updateElement(selected.id, { [key]: Number(event.target.value) })}/></label>)}</div></details>
            <details className="rounded border border-slate-100"><summary className="cursor-pointer bg-slate-50 px-2 py-1.5 text-[10px] font-bold">Border & Background</summary><div className="space-y-2 p-2 text-[10px]"><label className="flex items-center gap-2">Show border<input type="checkbox" checked={selected.border} onChange={event => updateElement(selected.id, { border: event.target.checked })}/></label><select className={input} value={selected.borderStyle} onChange={event => updateElement(selected.id, { borderStyle: event.target.value as ThermalElement['borderStyle'] })}><option>solid</option><option>dashed</option><option>dotted</option></select><label className="flex items-center gap-2">Border color<input type="color" value={selected.borderColor} onChange={event => updateElement(selected.id, { borderColor: event.target.value })}/></label><label className="flex items-center gap-2">Fill<input type="checkbox" checked={selected.background !== 'transparent'} onChange={event => updateElement(selected.id, { background: event.target.checked ? '#f3f4f6' : 'transparent' })}/><input type="color" value={selected.background === 'transparent' ? '#ffffff' : selected.background} onChange={event => updateElement(selected.id, { background: event.target.value })}/></label></div></details>
            {selected.kind === 'barcode' && <label className="block text-[10px]">Barcode format<select className={`${input} mt-1`} value={selected.barcodeFormat} onChange={event => updateElement(selected.id, { barcodeFormat: event.target.value })}>{['CODE128', 'EAN13', 'EAN8', 'UPC', 'CODE39'].map(format => <option key={format}>{format}</option>)}</select></label>}
            <div className="flex justify-between"><button className={`${button} text-red-600`} onClick={deleteSelected}><Trash2 size={12}/>Delete</button><button className={button} onClick={duplicateSelected}><Copy size={12}/>Duplicate</button></div>
          </div> : <div className="py-10 text-center text-xs text-slate-400">Select an element on the receipt to edit.</div>}
            <div className="mt-3 border-t border-slate-100 pt-2"><label className="flex items-center justify-between text-[10px]">Receipt height (mm)<input className={`${input} w-24`} type="number" min="100" max="500" value={template.heightMm} onChange={event => updateTemplate({ heightMm: Math.max(100, Math.min(500, Number(event.target.value))) })}/></label><label className="mt-2 flex items-center justify-between text-[10px]">Show grid<input type="checkbox" checked={showGrid} onChange={event => setShowGrid(event.target.checked)}/></label></div>
          </div>
        </aside>
      </div>
    </div>
    <div id="thermal-print-root" className="hidden">{template && <div className="thermal-print-page" style={{ width: `${widthMm}mm`, minHeight: `${template.heightMm}mm` }}>{template.elements.filter(item => item.visible).map(item => <div key={item.id} style={{ position: 'absolute', left: `${item.x}mm`, top: `${item.y}mm`, width: `${item.width}mm`, minHeight: `${item.height}mm`, fontFamily: item.fontFamily, fontSize: `${item.fontSize}pt`, fontWeight: item.bold ? 700 : 400, fontStyle: item.italic ? 'italic' : 'normal', textDecoration: item.underline ? 'underline' : 'none', textAlign: item.align, color: item.color, border: item.border ? `${item.borderWidth}mm ${item.borderStyle} ${item.borderColor}` : undefined, background: item.background === 'transparent' ? undefined : item.background, whiteSpace: 'pre-wrap' }}>{item.kind === 'itemTable' ? <div>{SAMPLE_ROWS.map(row => <div key={row.code} style={{ display: 'flex', justifyContent: 'space-between', borderBottom: '0.2mm dashed #888', padding: '1mm 0' }}><span>{row.name} × {row.qty}</span><span>{row.amount}</span></div>)}</div> : item.kind === 'qr' ? <QrPreview value={PREVIEW[item.field] ?? 'https://businesshub.example/invoice/SI-0002456'} /> : item.kind === 'barcode' ? <BarcodePreview value={PREVIEW[item.field] ?? 'SI-0002456'} format={item.barcodeFormat} height={item.height} /> : item.kind === 'line' ? <hr/> : item.kind === 'rect' ? null : item.kind === 'image' ? <span>{item.label}</span> : PREVIEW[item.field] ?? item.value.replace(/\{\{[^}]+\}\}/g, PREVIEW[item.field] ?? item.label)}</div>)}</div>}</div>
    <style>{`@media print { @page { size: ${template.paper === 'Custom' ? widthMm : PAPER_WIDTH[template.paper]}mm ${template.heightMm}mm; margin: 0; } body * { visibility: hidden !important; } #thermal-print-root, #thermal-print-root * { visibility: visible !important; } #thermal-print-root { display: block !important; position: fixed !important; inset: 0 auto auto 0 !important; } .thermal-print-page { position: relative; min-height: ${template.heightMm}mm !important; overflow: hidden !important; page-break-after: always; } .thermal-print-page:last-child { page-break-after: auto; } }`}</style>
    {notice && <div className="fixed bottom-3 right-3 z-50 rounded-md bg-slate-900 px-3 py-2 text-xs text-white shadow-lg print:hidden">{notice}<button className="ml-2" onClick={() => setNotice('')}><X size={12}/></button></div>}
    {modal && <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-3 print:hidden" onMouseDown={event => { if (event.target === event.currentTarget) setModal(null) }}><div className="w-full max-w-md rounded-lg border border-slate-200 bg-white p-4 shadow-xl">
      <div className="mb-3 flex items-center justify-between"><h2 className="font-semibold">{modal === 'custom' ? 'Add Custom Field / Element' : modal === 'remark' ? 'Edit Remark' : modal === 'footer' ? 'Edit Footer' : modal === 'share' ? 'Share Template' : modal === 'templates' ? 'Choose Invoice Template' : renameId ? 'Rename Template' : 'Save As Template'}</h2><button className={button} onClick={() => setModal(null)}><X size={14}/></button></div>
      {modal === 'templates' ? <div className="space-y-2"><label className="relative block"><Search size={12} className="absolute left-2 top-2 text-slate-400"/><input className={`${input} pl-7`} placeholder="Search templates..." value={search} onChange={event => setSearch(event.target.value)}/></label><div className="max-h-80 space-y-1 overflow-y-auto">{templates.filter(item => item.name.toLowerCase().includes(search.toLowerCase())).map(item => <article key={item.id} className={`rounded-md border p-2 ${activeId === item.id ? 'border-blue-400 bg-blue-50' : 'border-slate-200'}`}><button className="w-full text-left" onClick={() => { setActiveId(item.id); setSelectedId(item.elements[0]?.id ?? null); setModal(null) }}><span className="block truncate text-xs font-semibold">{item.name}</span><span className="mt-1 block text-[10px] text-slate-500">{item.type} · {item.paper === 'Custom' ? item.customWidth : PAPER_WIDTH[item.paper]}mm</span>{item.isDefault && <span className="mt-1 inline-flex items-center gap-1 rounded bg-emerald-100 px-1 text-[9px] text-emerald-700"><Check size={9}/>Default</span>}</button><div className="mt-2 flex flex-wrap gap-2 border-t border-slate-100 pt-2"><button className="text-[10px] text-blue-700" onClick={() => startRename(item)}>Rename</button><button className="text-[10px] text-blue-700" onClick={() => { const copy = { ...item, id: uid(), name: `${item.name} Copy`, isDefault: false, elements: item.elements.map(el => ({ ...el, id: uid() })) }; commit([...templates, copy]); setActiveId(copy.id) }}>Duplicate</button><button className="text-[10px] text-blue-700" onClick={() => setDefault(item.id)}>Set Default</button><button className="text-[10px] text-red-600" onClick={() => deleteTemplate(item.id)}>Delete</button></div></article>)}</div><div className="flex flex-wrap justify-between gap-2 border-t border-slate-100 pt-2"><button className={button} onClick={() => { setCustomName(''); setModal('save-as') }}><Plus size={12}/>New Template</button><label className={button}><Upload size={11}/>Import<input ref={fileRef} hidden type="file" accept=".json,application/json" onChange={event => void importTemplate(event.target.files?.[0])}/></label><button className={button} onClick={exportTemplate}><Download size={11}/>Export Current</button></div></div>
        : modal === 'custom' ? <div className="space-y-2"><input className={input} placeholder="Field name" value={customName} onChange={event => setCustomName(event.target.value)}/><input className={input} placeholder="ERP data source (optional)" value={customSource} onChange={event => setCustomSource(event.target.value)}/><select className={input} value={customType} onChange={event => setCustomType(event.target.value as ElementKind)}>{['text', 'itemTable', 'barcode', 'qr', 'image', 'line', 'rect'].map(kind => <option key={kind} value={kind}>{kind}</option>)}</select>{customType === 'text' && <textarea className={`${input} h-20 py-2`} value={customText} onChange={event => setCustomText(event.target.value)}/>}<button className={primary} onClick={addCustom}>Add to receipt</button></div>
        : modal === 'remark' || modal === 'footer' ? <div className="space-y-2"><textarea className={`${input} h-20 py-2`} value={customText} onChange={event => setCustomText(event.target.value)}/><button className={primary} onClick={applyRemarkFooter}>Apply</button></div>
          : modal === 'share' ? <div className="space-y-2"><p className="text-xs text-slate-600">Copy this thermal layout as JSON.</p><button className={primary} onClick={() => void share()}><Copy size={13}/>Copy Template</button></div>
            : <div className="space-y-2"><input className={input} autoFocus placeholder="Template name" value={customName} onChange={event => setCustomName(event.target.value)}/><div className="flex justify-end gap-2"><button className={button} onClick={() => setModal(null)}>Cancel</button><button className={primary} onClick={renameId ? renameTemplate : customName.trim() ? saveAs : newTemplate}>{renameId ? 'Rename' : customName.trim() ? 'Save Copy' : 'Create New'}</button></div></div>}
    </div></div>}
  </DndContext>
}
