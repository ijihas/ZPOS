// A supplier chooser for document headers: shows the chosen supplier and opens "Select Supplier".
import { Building2, ChevronDown } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { SupplierRef } from '../api'
import { SupplierPickerModal } from './SupplierDialogs'

export function SupplierField({ supplier, onChange, readOnly, error }: { supplier: SupplierRef | null; onChange: (s: SupplierRef) => void; readOnly?: boolean; error?: string }) {
  const { t } = useTranslation('inventory')
  const [open, setOpen] = useState(false)
  return (
    <div>
      <p className="text-[13px] font-medium text-ink">{t('invoice.supplier')} *</p>
      <button
        type="button"
        disabled={readOnly}
        onClick={() => setOpen(true)}
        aria-invalid={!!error}
        className={`focus-ring mt-1.5 flex h-9 w-full items-center justify-between gap-2 rounded-lg border bg-white px-3 text-start text-[13px] disabled:bg-gray-50 ${error ? 'border-red-400' : 'border-line hover:border-gray-300'}`}
      >
        <span className={`flex min-w-0 items-center gap-2 ${supplier ? 'text-ink' : 'text-muted'}`}>
          <Building2 size={15} strokeWidth={1.75} aria-hidden="true" className="shrink-0 text-muted" />
          <span className="truncate">{supplier ? `${supplier.name} · ${supplier.code}` : t('invoice.chooseSupplier')}</span>
        </span>
        {!readOnly && <ChevronDown size={15} aria-hidden="true" className="text-muted" />}
      </button>
      {error && <p className="mt-1 text-xs text-red-600">{error}</p>}
      <SupplierPickerModal open={open} onClose={() => setOpen(false)} onPick={onChange} />
    </div>
  )
}
