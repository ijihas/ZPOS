// Purchase order (optional, spec 5.12): supplier, dates and lines. Drafts are edited and saved; "Send to supplier"
// opens the order so invoices can import its open quantities; an open order can be closed or cancelled. Orders move
// no stock.
import { ArrowLeft, Ban, CheckCircle2, Save, Send } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { useTaxSettings } from '@/core/settings/companySettingsApi'
import { isApiError } from '@/shared/api/client'
import { errorMessage } from '@/shared/forms'
import { Button, ConfirmDialog, FormError, Skeleton, Spinner, useToast } from '@/shared/ui'
import { usePurchaseOrder, useSavePurchaseOrder, useSetOrderStatus, type PurchaseOrder, type PurchaseOrderStatus, type SupplierRef } from '../api'
import { DateField, StatusPill } from '../components/common'
import { dateInput, today, useFormat } from '../components/format'
import { PurchaseLinesGrid } from '../components/PurchaseLines'
import { lineFromSaved, toInput, totals, type LineDraft } from '../components/purchaseLineDrafts'
import { SupplierField } from '../components/SupplierField'

export default function PurchaseOrderPage() {
  const { id } = useParams()
  const order = usePurchaseOrder(id)
  const { t } = useTranslation('inventory')
  if (id && order.isPending) return <Skeleton className="h-96 w-full rounded-xl" />
  if (id && order.isError) return <FormError message={errorMessage(t, order.error)} />
  return <OrderEditor key={order.data?.id ?? 'new'} order={order.data} />
}

function OrderEditor({ order }: { order?: PurchaseOrder }) {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const toast = useToast()
  const f = useFormat()
  const tax = useTaxSettings()
  const save = useSavePurchaseOrder()
  const setStatus = useSetOrderStatus()
  const readOnly = !!order && order.status !== 'Draft'
  const [supplier, setSupplier] = useState<SupplierRef | null>(order?.supplier ?? null)
  const [date, setDate] = useState(dateInput(order?.date) || today())
  const [expected, setExpected] = useState(dateInput(order?.expectedDate))
  const [inclusive, setInclusive] = useState(order?.pricesIncludeTax ?? false)
  const [notes, setNotes] = useState(order?.notes ?? '')
  const [lines, setLines] = useState<LineDraft[]>(() => (order?.lines ?? []).map((l) => lineFromSaved(l)))
  const [error, setError] = useState<string | null>(null)
  const [confirm, setConfirm] = useState<PurchaseOrderStatus | null>(null)
  const taxed = (tax.data?.taxMode ?? 'None') !== 'None'
  const sum = useMemo(() => totals(lines, inclusive), [lines, inclusive])

  const submit = () => {
    if (!supplier) return setError(t('problems.supplier'))
    if (lines.length === 0) return setError(t('problems.noLines'))
    setError(null)
    save.mutate(
      { id: order?.id, supplierId: supplier.id, date, expectedDate: expected || null, pricesIncludeTax: inclusive, notes: notes || undefined, lines: lines.map(toInput) },
      {
        onSuccess: (saved) => {
          toast.success(t('order.saved', { number: saved.number }))
          if (!order) navigate(`/inventory/purchases/orders/${saved.id}`, { replace: true })
        },
        onError: (e) => setError(isApiError(e) ? errorMessage(t, e) : t('errors.generic', { ns: 'common' })),
      },
    )
  }

  const changeStatus = (status: PurchaseOrderStatus) =>
    order &&
    setStatus.mutate(
      { id: order.id, status },
      { onSuccess: () => (setConfirm(null), toast.success(t(`order.status${status}`))), onError: (e) => (setConfirm(null), toast.error(errorMessage(t, e))) },
    )

  return (
    <section className="space-y-4">
      <Link to="/inventory/purchases?tab=orders" className="focus-ring inline-flex items-center gap-1.5 rounded text-[13px] text-muted hover:text-ink">
        <ArrowLeft size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
        {t('order.back')}
      </Link>
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-center gap-2">
          <h1 className="text-lg font-bold text-ink">{t('order.title')}</h1>
          {order && <span className="text-[13px] text-muted" dir="ltr">{order.number}</span>}
          <StatusPill status={order?.status ?? 'Draft'} />
        </div>
        <div className="flex flex-wrap gap-2">
          {!readOnly && (
            <Button variant="outline" onClick={submit} disabled={save.isPending}>
              {save.isPending ? <Spinner /> : <Save size={15} strokeWidth={1.75} aria-hidden="true" />}
              {t('order.save')}
            </Button>
          )}
          {order?.status === 'Draft' && (
            <Button onClick={() => setConfirm('Open')}>
              <Send size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
              {t('order.send')}
            </Button>
          )}
          {order?.status === 'Open' && (
            <Button variant="outline" onClick={() => setConfirm('Closed')}>
              <CheckCircle2 size={15} strokeWidth={1.75} aria-hidden="true" />
              {t('order.close')}
            </Button>
          )}
          {(order?.status === 'Draft' || order?.status === 'Open') && (
            <Button variant="ghost" onClick={() => setConfirm('Cancelled')} className="hover:text-red-600">
              <Ban size={15} strokeWidth={1.75} aria-hidden="true" />
              {t('order.cancel')}
            </Button>
          )}
        </div>
      </div>
      <FormError message={error} />

      <div className="grid grid-cols-1 gap-4 rounded-xl border border-line bg-white p-5 sm:grid-cols-2 lg:grid-cols-4">
        <div className="sm:col-span-2">
          <SupplierField supplier={supplier} onChange={setSupplier} readOnly={readOnly} />
        </div>
        <DateField label={t('order.date')} value={date} onChange={setDate} readOnly={readOnly} />
        <DateField label={t('order.expectedDate')} value={expected} onChange={setExpected} readOnly={readOnly} />
        {taxed && (
          <label className="flex items-center gap-2 text-[13px] text-ink">
            <input type="checkbox" checked={inclusive} disabled={readOnly} onChange={(e) => setInclusive(e.target.checked)} className="size-4 accent-brand-600" />
            {t('invoice.taxInclusive')}
          </label>
        )}
        <label className="block sm:col-span-2 lg:col-span-3">
          <span className="text-[13px] font-medium text-ink">{t('invoice.notes')}</span>
          <input value={notes} onChange={(e) => setNotes(e.target.value)} disabled={readOnly} className="focus-ring mt-1.5 h-9 w-full rounded-lg border border-line px-3 text-[13px] disabled:bg-gray-50" />
        </label>
      </div>

      <div className="rounded-xl border border-line bg-white">
        <PurchaseLinesGrid
          lines={lines}
          onChange={setLines}
          readOnly={readOnly}
          inclusive={inclusive}
          taxed={taxed}
          defaultRate={tax.data?.defaultTaxRate ?? 0}
          allowedRates={tax.data?.allowedRates ?? [0]}
          branchId={order?.branchId ?? null}
        />
        {order && order.status !== 'Draft' && (
          <p className="border-t border-line px-3 py-2 text-xs text-muted">
            {t('order.received', { received: f.qty(order.lines.reduce((s, l) => s + l.receivedQuantity, 0)), ordered: f.qty(order.lines.reduce((s, l) => s + l.quantity, 0)) })}
          </p>
        )}
        <div className="flex justify-end border-t border-line px-5 py-3 text-[15px] font-semibold text-ink">
          {t('totals.grandTotal')}: <span className="ms-2 tabular-nums" dir="ltr">{f.money(sum.total)}</span>
        </div>
      </div>

      <ConfirmDialog
        open={!!confirm}
        danger={confirm === 'Cancelled'}
        title={confirm ? t(`order.confirm${confirm}Title`) : ''}
        body={confirm ? t(`order.confirm${confirm}Body`) : ''}
        confirmLabel={confirm === 'Open' ? t('order.send') : confirm === 'Closed' ? t('order.close') : t('order.cancel')}
        busy={setStatus.isPending}
        onClose={() => setConfirm(null)}
        onConfirm={() => confirm && changeStatus(confirm)}
      />
    </section>
  )
}
