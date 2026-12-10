export type InvoiceStatus = 'Draft' | 'Posted'

export type InvoiceSummary = {
  id: string
  number: string
  customer: string
  date: string
  employee: string
  total: number
  status: InvoiceStatus
}

const storageKey = 'businesshub.salesInvoices'

const demoInvoices: InvoiceSummary[] = [
  { id: 'si-125', number: 'SI-2026-000125', customer: 'Al Noor Supermarket W.L.L.', date: '2026-12-09', employee: 'Mohammed R', total: 17.875, status: 'Draft' },
  { id: 'si-124', number: 'SI-2026-000124', customer: 'Fatima Trading Co.', date: '2026-12-08', employee: 'Aisha K', total: 62.5, status: 'Posted' },
  { id: 'si-123', number: 'SI-2026-000123', customer: 'Muharraq Mini Mart', date: '2026-12-08', employee: 'Sarah M', total: 148.25, status: 'Posted' },
  { id: 'si-122', number: 'SI-2026-000122', customer: 'Walk-in Customer', date: '2026-12-07', employee: 'Mohammed R', total: 8.3, status: 'Posted' },
]

export function getInvoiceList(): InvoiceSummary[] {
  if (typeof window === 'undefined') return demoInvoices
  try {
    const stored = window.localStorage.getItem(storageKey)
    if (stored) {
      const parsed: unknown = JSON.parse(stored)
      if (Array.isArray(parsed)) return parsed as InvoiceSummary[]
    }
  } catch {
    // Fall back to the preview data if local storage is unavailable or invalid.
  }
  return demoInvoices
}

export function getInvoice(id: string): InvoiceSummary | undefined {
  return getInvoiceList().find((invoice) => invoice.id === id)
}

export function saveInvoice(invoice: InvoiceSummary): void {
  const invoices = getInvoiceList()
  const updated = invoices.some((item) => item.id === invoice.id)
    ? invoices.map((item) => item.id === invoice.id ? invoice : item)
    : [invoice, ...invoices]
  window.localStorage.setItem(storageKey, JSON.stringify(updated))
}

export function removeInvoice(id: string): InvoiceSummary[] {
  const updated = getInvoiceList().filter((invoice) => invoice.id !== id)
  window.localStorage.setItem(storageKey, JSON.stringify(updated))
  return updated
}

export function createInvoiceId(): string {
  return globalThis.crypto?.randomUUID?.() ?? `si-${Date.now()}`
}

export function nextInvoiceNumber(): string {
  const maxSequence = getInvoiceList().reduce((max, invoice) => {
    const sequence = Number(invoice.number.split('-').at(-1) ?? 0)
    return Math.max(max, Number.isFinite(sequence) ? sequence : 0)
  }, 0)
  return `SI-${new Date().getFullYear()}-${String(maxSequence + 1).padStart(6, '0')}`
}
