// Small shared components of the inventory screens: document status pills, section tabs and a date field.
import { useTranslation } from 'react-i18next'
import { NavLink } from 'react-router'
import type { DocumentStatus, PurchaseOrderStatus, StockState } from '../api'

const statusTone: Record<string, string> = {
  Draft: 'bg-gray-100 text-muted',
  Posting: 'bg-amber-50 text-amber-700',
  Posted: 'bg-emerald-50 text-emerald-700',
  Open: 'bg-brand-50 text-brand-700',
  Closed: 'bg-emerald-50 text-emerald-700',
  Cancelled: 'bg-red-50 text-red-700',
  InStock: 'bg-emerald-50 text-emerald-700',
  Low: 'bg-amber-50 text-amber-700',
  Out: 'bg-red-50 text-red-700',
  NotTracked: 'bg-gray-100 text-muted',
}

export function StatusPill({ status }: { status: DocumentStatus | PurchaseOrderStatus | StockState }) {
  const { t } = useTranslation('inventory')
  return (
    <span className={`inline-flex h-5 items-center rounded-md px-2 text-[11px] leading-none font-medium whitespace-nowrap ${statusTone[status] ?? statusTone.Draft}`}>
      {t(`status.${status}`)}
    </span>
  )
}

/** Second-level tabs inside an inventory section (Purchases: invoices / orders / returns …). */
export function SectionTabs({ tabs, label }: { tabs: { to: string; label: string; end?: boolean }[]; label: string }) {
  return (
    <nav aria-label={label} className="mb-4 flex gap-1 overflow-x-auto rounded-xl bg-gray-100/80 p-1 [scrollbar-width:none]">
      {tabs.map((tab) => (
        <NavLink
          key={tab.to}
          to={tab.to}
          end={tab.end}
          className={({ isActive }) =>
            `focus-ring flex h-8 shrink-0 items-center rounded-lg px-3 text-[13px] font-medium whitespace-nowrap transition-colors ${
              isActive ? 'bg-white text-ink shadow-sm ring-1 ring-line' : 'text-muted hover:text-ink'
            }`
          }
        >
          {tab.label}
        </NavLink>
      ))}
    </nav>
  )
}

export function DateField({ label, value, onChange, readOnly }: { label: string; value: string; onChange: (v: string) => void; readOnly?: boolean }) {
  return (
    <label className="block">
      <span className="text-[13px] font-medium text-ink">{label}</span>
      <input type="date" value={value} onChange={(e) => onChange(e.target.value)} disabled={readOnly} className="focus-ring mt-1.5 h-9 w-full rounded-lg border border-line px-3 text-[13px] disabled:bg-gray-50" />
    </label>
  )
}
