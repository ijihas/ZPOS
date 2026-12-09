// Stock transfer between branches (spec 5.12): goods leave the source at its average cost and arrive at the
// destination at that same cost, so the company's stock value does not change. Draft → post.
import { ArrowLeft, ArrowLeftRight, Save, Send } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { useBranches } from '@/core/settings/api'
import { useSession } from '@/shared/api/session'
import { errorMessage } from '@/shared/forms'
import { Button, ConfirmDialog, FormError, Skeleton, Spinner, useToast } from '@/shared/ui'
import { usePostTransfer, useSaveTransfer, useTransfer, type Transfer } from '../api'
import { DateField, StatusPill } from '../components/common'
import { dateInput, today, useFormat } from '../components/format'
import { StockLinesGrid } from '../components/StockLines'
import { stockLineFromSaved, type StockLineDraft } from '../components/stockLineDrafts'

export default function TransferPage() {
  const { id } = useParams()
  const transfer = useTransfer(id)
  const { t } = useTranslation('inventory')
  if (id && transfer.isPending) return <Skeleton className="h-80 w-full rounded-xl" />
  if (id && transfer.isError) return <FormError message={errorMessage(t, transfer.error)} />
  return <TransferEditor key={transfer.data?.id ?? 'new'} transfer={transfer.data} />
}

function TransferEditor({ transfer }: { transfer?: Transfer }) {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const toast = useToast()
  const f = useFormat()
  const session = useSession()
  const branches = useBranches()
  const save = useSaveTransfer()
  const post = usePostTransfer()
  const readOnly = !!transfer && transfer.status !== 'Draft'
  const [from, setFrom] = useState(transfer?.fromBranchId ?? session?.branchId ?? '')
  const [to, setTo] = useState(transfer?.toBranchId ?? '')
  const [date, setDate] = useState(dateInput(transfer?.date) || today())
  const [notes, setNotes] = useState(transfer?.notes ?? '')
  const [lines, setLines] = useState<StockLineDraft[]>(() => (transfer?.lines ?? []).map(stockLineFromSaved))
  const [error, setError] = useState<string | null>(null)
  const [confirming, setConfirming] = useState(false)
  const active = branches.data?.filter((b) => b.status === 'Active') ?? []

  const submit = async () => {
    if (!from || !to) return setError(t('stockDocs.chooseBranches'))
    if (from === to) return setError(t('stockDocs.sameBranch'))
    if (lines.length === 0 || lines.some((l) => !(Number(l.quantity) > 0))) return setError(t('stockDocs.checkQuantities'))
    setError(null)
    try {
      const saved = await save.mutateAsync({ id: transfer?.id, fromBranchId: from, toBranchId: to, date, notes: notes || undefined,
        lines: lines.map((l) => ({ itemId: l.itemId, quantity: Number(l.quantity), unit: l.unit })) })
      toast.success(t('stockDocs.saved', { number: saved.number }))
      if (!transfer) navigate(`/inventory/stock/transfers/${saved.id}`, { replace: true })
      return saved
    } catch (e) {
      setError(errorMessage(t, e))
    }
  }

  const doPost = () =>
    transfer &&
    post.mutate(transfer.id, {
      onSuccess: (p) => {
        setConfirming(false)
        toast.success(t('stockDocs.transferPosted', { number: p.number, value: f.money(p.totalValue) }))
        if (p.negativeStockItems.length) toast.error(t('stockDocs.negativeWarning', { count: p.negativeStockItems.length }))
      },
      onError: (e) => (setConfirming(false), setError(errorMessage(t, e))),
    })

  const branchSelect = (label: string, value: string, onChange: (v: string) => void, exclude?: string) => (
    <label className="block">
      <span className="text-[13px] font-medium text-ink">{label}</span>
      <select value={value} onChange={(e) => onChange(e.target.value)} disabled={readOnly || !!transfer} className="focus-ring mt-1.5 h-9 w-full rounded-lg border border-line px-3 text-[13px] disabled:bg-gray-50">
        <option value="">{t('stockDocs.chooseBranch')}</option>
        {active.filter((b) => b.id !== exclude).map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
      </select>
    </label>
  )

  return (
    <section className="space-y-4">
      <Link to="/inventory/stock?tab=transfers" className="focus-ring inline-flex items-center gap-1.5 rounded text-[13px] text-muted hover:text-ink">
        <ArrowLeft size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
        {t('stockDocs.back')}
      </Link>
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-center gap-2">
          <h1 className="text-lg font-bold text-ink">{t('stockDocs.transferTitle')}</h1>
          {transfer && <span className="text-[13px] text-muted" dir="ltr">{transfer.number}</span>}
          <StatusPill status={transfer?.status ?? 'Draft'} />
        </div>
        {!readOnly && (
          <div className="flex gap-2">
            <Button variant="outline" onClick={() => void submit()} disabled={save.isPending}>
              {save.isPending ? <Spinner /> : <Save size={15} strokeWidth={1.75} aria-hidden="true" />}
              {t('invoice.saveDraft')}
            </Button>
            {transfer && (
              <Button onClick={async () => (await submit()) && setConfirming(true)} disabled={save.isPending || post.isPending}>
                <Send size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
                {t('stockDocs.post')}
              </Button>
            )}
          </div>
        )}
      </div>
      <FormError message={error} />
      <div className="grid grid-cols-1 items-end gap-4 rounded-xl border border-line bg-white p-5 sm:grid-cols-[1fr_auto_1fr_200px]">
        {branchSelect(t('stockDocs.from'), from, setFrom, to)}
        <ArrowLeftRight size={18} aria-hidden="true" className="mx-auto mb-2 hidden text-muted sm:block rtl:-scale-x-100" />
        {branchSelect(t('stockDocs.to'), to, setTo, from)}
        <DateField label={t('purchases.date')} value={date} onChange={setDate} readOnly={readOnly} />
        <label className="block sm:col-span-4">
          <span className="text-[13px] font-medium text-ink">{t('invoice.notes')}</span>
          <input value={notes} onChange={(e) => setNotes(e.target.value)} disabled={readOnly} maxLength={1000} className="focus-ring mt-1.5 h-9 w-full rounded-lg border border-line px-3 text-[13px] disabled:bg-gray-50" />
        </label>
      </div>
      <div className="rounded-xl border border-line bg-white">
        <StockLinesGrid lines={lines} onChange={setLines} readOnly={readOnly} branchId={from || null} mode="transfer" />
        {readOnly && (
          <p className="border-t border-line px-5 py-3 text-end text-[13px] font-semibold text-ink">
            {t('stockDocs.valueMoved')}: <span className="tabular-nums" dir="ltr">{f.money(transfer?.totalValue ?? 0)}</span>
          </p>
        )}
      </div>
      <ConfirmDialog open={confirming} title={t('stockDocs.postTransferTitle')} body={t('stockDocs.postTransferBody')} confirmLabel={t('stockDocs.post')}
        busy={post.isPending} onClose={() => setConfirming(false)} onConfirm={doPost} />
    </section>
  )
}
