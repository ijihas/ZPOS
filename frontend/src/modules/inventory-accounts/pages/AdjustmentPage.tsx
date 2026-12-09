// Stock adjustment (spec 5.12): corrects stock at one branch with a reason (damage, expiry, count correction, theft,
// samples, other). A negative change removes stock at the average cost; a positive one adds it at the cost given (or
// the average). Stock may go below zero, with a warning. Draft → post.
import { ArrowLeft, Save, Send } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { useBranches } from '@/core/settings/api'
import { useSession } from '@/shared/api/session'
import { errorMessage } from '@/shared/forms'
import { Button, ConfirmDialog, FormError, Skeleton, Spinner, useToast } from '@/shared/ui'
import { useAdjustment, usePostAdjustment, useSaveAdjustment, type Adjustment, type AdjustmentReason } from '../api'
import { DateField, StatusPill } from '../components/common'
import { dateInput, today, useFormat } from '../components/format'
import { StockLinesGrid } from '../components/StockLines'
import { stockLineFromSaved, type StockLineDraft } from '../components/stockLineDrafts'

const REASONS: AdjustmentReason[] = ['Damage', 'Expiry', 'CountCorrection', 'Theft', 'Sample', 'Other']

export default function AdjustmentPage() {
  const { id } = useParams()
  const adjustment = useAdjustment(id)
  const { t } = useTranslation('inventory')
  if (id && adjustment.isPending) return <Skeleton className="h-80 w-full rounded-xl" />
  if (id && adjustment.isError) return <FormError message={errorMessage(t, adjustment.error)} />
  return <AdjustmentEditor key={adjustment.data?.id ?? 'new'} adjustment={adjustment.data} />
}

function AdjustmentEditor({ adjustment }: { adjustment?: Adjustment }) {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const toast = useToast()
  const f = useFormat()
  const session = useSession()
  const branches = useBranches()
  const save = useSaveAdjustment()
  const post = usePostAdjustment()
  const readOnly = !!adjustment && adjustment.status !== 'Draft'
  const [branchId, setBranchId] = useState(adjustment?.branchId ?? session?.branchId ?? '')
  const [reason, setReason] = useState<AdjustmentReason>(adjustment?.reason ?? 'CountCorrection')
  const [date, setDate] = useState(dateInput(adjustment?.date) || today())
  const [notes, setNotes] = useState(adjustment?.notes ?? '')
  const [lines, setLines] = useState<StockLineDraft[]>(() => (adjustment?.lines ?? []).map(stockLineFromSaved))
  const [error, setError] = useState<string | null>(null)
  const [confirming, setConfirming] = useState(false)
  const net = lines.reduce((s, l) => s + Number(l.quantity || 0), 0)

  const submit = async () => {
    if (lines.length === 0 || lines.some((l) => !Number(l.quantity))) return setError(t('stockDocs.checkQuantities'))
    setError(null)
    try {
      const saved = await save.mutateAsync({ id: adjustment?.id, branchId: branchId || undefined, reason, date, notes: notes || undefined,
        lines: lines.map((l) => ({ itemId: l.itemId, quantityChange: Number(l.quantity), unitCost: l.unitCost === '' ? null : Number(l.unitCost) })) })
      toast.success(t('stockDocs.saved', { number: saved.number }))
      if (!adjustment) navigate(`/inventory/stock/adjustments/${saved.id}`, { replace: true })
      return saved
    } catch (e) {
      setError(errorMessage(t, e))
    }
  }

  const doPost = () =>
    adjustment &&
    post.mutate(adjustment.id, {
      onSuccess: (p) => {
        setConfirming(false)
        toast.success(t('stockDocs.adjustmentPosted', { number: p.number, value: f.money(p.totalValue) }))
        if (p.negativeStockItems.length) toast.error(t('stockDocs.negativeWarning', { count: p.negativeStockItems.length }))
      },
      onError: (e) => (setConfirming(false), setError(errorMessage(t, e))),
    })

  return (
    <section className="space-y-4">
      <Link to="/inventory/stock?tab=adjustments" className="focus-ring inline-flex items-center gap-1.5 rounded text-[13px] text-muted hover:text-ink">
        <ArrowLeft size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
        {t('stockDocs.back')}
      </Link>
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-center gap-2">
          <h1 className="text-lg font-bold text-ink">{t('stockDocs.adjustmentTitle')}</h1>
          {adjustment && <span className="text-[13px] text-muted" dir="ltr">{adjustment.number}</span>}
          <StatusPill status={adjustment?.status ?? 'Draft'} />
        </div>
        {!readOnly && (
          <div className="flex gap-2">
            <Button variant="outline" onClick={() => void submit()} disabled={save.isPending}>
              {save.isPending ? <Spinner /> : <Save size={15} strokeWidth={1.75} aria-hidden="true" />}
              {t('invoice.saveDraft')}
            </Button>
            {adjustment && (
              <Button onClick={async () => (await submit()) && setConfirming(true)} disabled={save.isPending || post.isPending}>
                <Send size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
                {t('stockDocs.post')}
              </Button>
            )}
          </div>
        )}
      </div>
      <FormError message={error} />
      <div className="grid grid-cols-1 gap-4 rounded-xl border border-line bg-white p-5 sm:grid-cols-3">
        <label className="block">
          <span className="text-[13px] font-medium text-ink">{t('stock.branch')}</span>
          <select value={branchId} onChange={(e) => setBranchId(e.target.value)} disabled={readOnly} className="focus-ring mt-1.5 h-9 w-full rounded-lg border border-line px-3 text-[13px] disabled:bg-gray-50">
            <option value="">{t('opening.myBranch')}</option>
            {branches.data?.filter((b) => b.status === 'Active').map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
          </select>
        </label>
        <label className="block">
          <span className="text-[13px] font-medium text-ink">{t('stockDocs.reason')}</span>
          <select value={reason} onChange={(e) => setReason(e.target.value as AdjustmentReason)} disabled={readOnly} className="focus-ring mt-1.5 h-9 w-full rounded-lg border border-line px-3 text-[13px] disabled:bg-gray-50">
            {REASONS.map((r) => <option key={r} value={r}>{t(`reasons.${r}`)}</option>)}
          </select>
        </label>
        <DateField label={t('purchases.date')} value={date} onChange={setDate} readOnly={readOnly} />
        <label className="block sm:col-span-3">
          <span className="text-[13px] font-medium text-ink">{t('invoice.notes')}</span>
          <input value={notes} onChange={(e) => setNotes(e.target.value)} disabled={readOnly} maxLength={1000} className="focus-ring mt-1.5 h-9 w-full rounded-lg border border-line px-3 text-[13px] disabled:bg-gray-50" />
        </label>
        {!readOnly && <p className="text-xs text-muted sm:col-span-3">{t('stockDocs.adjustmentHint')}</p>}
      </div>
      <div className="rounded-xl border border-line bg-white">
        <StockLinesGrid lines={lines} onChange={setLines} readOnly={readOnly} branchId={branchId || session?.branchId || null} mode="adjustment" />
        <p className="border-t border-line px-5 py-3 text-end text-[13px] text-ink">
          {readOnly
            ? <>{t('stockDocs.adjustmentValue')}: <span className="font-semibold tabular-nums" dir="ltr">{f.money(adjustment?.totalValue ?? 0)}</span></>
            : t('stockDocs.netChange', { qty: f.qty(net) })}
        </p>
      </div>
      <ConfirmDialog open={confirming} title={t('stockDocs.postAdjustmentTitle')} body={t('stockDocs.postAdjustmentBody')} confirmLabel={t('stockDocs.post')}
        busy={post.isPending} onClose={() => setConfirming(false)} onConfirm={doPost} />
    </section>
  )
}
