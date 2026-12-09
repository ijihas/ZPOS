// Purchase return (spec 5.12): goods sent back to a supplier, optionally against one of its posted invoices (then no
// item can go back beyond what that invoice received). Posting takes the stock out at the average cost and lowers
// what is owed to the supplier.
import { ArrowLeft, Save, Send } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { useTaxSettings } from '@/core/settings/companySettingsApi'
import { isApiError } from '@/shared/api/client'
import { usePermission } from '@/shared/api/session'
import { errorMessage } from '@/shared/forms'
import { Button, FormError, Skeleton, Spinner, useToast } from '@/shared/ui'
import { usePostPurchaseReturn, usePurchaseInvoices, usePurchaseReturn, useSavePurchaseReturn, type PurchaseReturn, type SupplierRef } from '../api'
import { DateField, StatusPill } from '../components/common'
import { dateInput, today, useFormat } from '../components/format'
import { PostConfirmDialog, UnableToPostDialog } from '../components/PurchaseDialogs'
import { PurchaseLinesGrid } from '../components/PurchaseLines'
import { lineFromSaved, toInput, totals, type LineDraft } from '../components/purchaseLineDrafts'
import { useProblemText } from '../components/problems'
import { SupplierField } from '../components/SupplierField'

export default function PurchaseReturnPage() {
  const { id } = useParams()
  const ret = usePurchaseReturn(id)
  const { t } = useTranslation('inventory')
  if (id && ret.isPending) return <Skeleton className="h-96 w-full rounded-xl" />
  if (id && ret.isError) return <FormError message={errorMessage(t, ret.error)} />
  return <ReturnEditor key={ret.data?.id ?? 'new'} ret={ret.data} />
}

function ReturnEditor({ ret }: { ret?: PurchaseReturn }) {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const toast = useToast()
  const f = useFormat()
  const tax = useTaxSettings()
  const canPost = usePermission('inventory.purchases.post')
  const save = useSavePurchaseReturn()
  const post = usePostPurchaseReturn()
  const problemText = useProblemText()

  const readOnly = !!ret && ret.status !== 'Draft'
  const [supplier, setSupplier] = useState<SupplierRef | null>(ret?.supplier ?? null)
  const invoices = usePurchaseInvoices({ status: 'Posted', page: 1, supplierId: supplier?.id }, !!supplier)
  const [invoiceId, setInvoiceId] = useState(ret?.purchaseInvoiceId ?? '')
  const [date, setDate] = useState(dateInput(ret?.date) || today())
  const [reason, setReason] = useState(ret?.reason ?? '')
  const [inclusive] = useState(ret?.pricesIncludeTax ?? false)
  const [lines, setLines] = useState<LineDraft[]>(() => (ret?.lines ?? []).map((l) => lineFromSaved(l)))
  const [error, setError] = useState<string | null>(null)
  const [problems, setProblems] = useState<string[]>([])
  const [confirming, setConfirming] = useState(false)
  const [warnings, setWarnings] = useState<string[]>([])
  const taxed = (tax.data?.taxMode ?? 'None') !== 'None'
  const sum = useMemo(() => totals(lines, inclusive), [lines, inclusive])
  const supplierInvoices = invoices.data?.items ?? []

  const body = () => ({
    id: ret?.id,
    supplierId: supplier?.id ?? '',
    purchaseInvoiceId: invoiceId || null,
    date,
    pricesIncludeTax: inclusive,
    reason: reason || undefined,
    lines: lines.map(toInput),
  })

  const submit = async (thenPost = false) => {
    if (!supplier) return setError(t('problems.supplier'))
    if (lines.length === 0) return setError(t('problems.noLines'))
    setError(null)
    try {
      const saved = await save.mutateAsync(body())
      if (!thenPost) toast.success(t('return.saved', { number: saved.number }))
      if (!ret) navigate(`/inventory/purchases/returns/${saved.id}`, { replace: true })
      if (thenPost && ret) setConfirming(true)
    } catch (e) {
      setError(errorMessage(t, e))
    }
  }

  const doPost = () =>
    ret &&
    post.mutate(ret.id, {
      onSuccess: (posted) => {
        setConfirming(false)
        toast.success(t('return.posted', { number: posted.number }))
        if (posted.negativeStockItems.length) setWarnings([t('stockDocs.negativeWarning', { count: posted.negativeStockItems.length })])
      },
      onError: (e) => {
        setConfirming(false)
        if (isApiError(e) && e.problem.errors) setProblems(Object.entries(e.problem.errors).map(([field, m]) => problemText(field, m[0])))
        else toast.error(errorMessage(t, e))
      },
    })

  return (
    <section className="space-y-4">
      <Link to="/inventory/purchases?tab=returns" className="focus-ring inline-flex items-center gap-1.5 rounded text-[13px] text-muted hover:text-ink">
        <ArrowLeft size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
        {t('return.back')}
      </Link>
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-center gap-2">
          <h1 className="text-lg font-bold text-ink">{t('return.title')}</h1>
          {ret && <span className="text-[13px] text-muted" dir="ltr">{ret.number}</span>}
          <StatusPill status={ret?.status ?? 'Draft'} />
        </div>
        {!readOnly && (
          <div className="flex gap-2">
            <Button variant="outline" onClick={() => void submit()} disabled={save.isPending}>
              {save.isPending ? <Spinner /> : <Save size={15} strokeWidth={1.75} aria-hidden="true" />}
              {t('invoice.saveDraft')}
            </Button>
            {canPost && ret && (
              <Button onClick={() => void submit(true)} disabled={save.isPending || post.isPending}>
                <Send size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
                {t('return.post')}
              </Button>
            )}
          </div>
        )}
      </div>
      <FormError message={error} />
      {warnings.map((w) => (
        <p key={w} role="status" className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-xs text-amber-800">{w}</p>
      ))}

      <div className="grid grid-cols-1 gap-4 rounded-xl border border-line bg-white p-5 sm:grid-cols-2 lg:grid-cols-4">
        <div className="sm:col-span-2">
          <SupplierField supplier={supplier} onChange={(s) => (setSupplier(s), setInvoiceId(''))} readOnly={readOnly} />
        </div>
        <label className="block">
          <span className="text-[13px] font-medium text-ink">{t('return.invoice')}</span>
          <select value={invoiceId} onChange={(e) => setInvoiceId(e.target.value)} disabled={readOnly} className="focus-ring mt-1.5 h-9 w-full rounded-lg border border-line px-3 text-[13px] disabled:bg-gray-50">
            <option value="">{t('return.noInvoice')}</option>
            {ret?.purchaseInvoiceId && !supplierInvoices.some((i) => i.id === ret.purchaseInvoiceId) && <option value={ret.purchaseInvoiceId}>{ret.purchaseInvoiceNumber}</option>}
            {supplierInvoices.map((i) => (
              <option key={i.id} value={i.id}>
                {i.number} · {i.supplierInvoiceNumber}
              </option>
            ))}
          </select>
        </label>
        <DateField label={t('return.date')} value={date} onChange={setDate} readOnly={readOnly} />
        <label className="block sm:col-span-2 lg:col-span-4">
          <span className="text-[13px] font-medium text-ink">{t('return.reason')}</span>
          <input value={reason} onChange={(e) => setReason(e.target.value)} disabled={readOnly} maxLength={500} placeholder={t('return.reasonPlaceholder')} className="focus-ring mt-1.5 h-9 w-full rounded-lg border border-line px-3 text-[13px] disabled:bg-gray-50" />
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
          branchId={ret?.branchId ?? null}
        />
        <div className="flex justify-end border-t border-line px-5 py-3 text-[15px] font-semibold text-ink">
          {t('return.total')}: <span className="ms-2 tabular-nums" dir="ltr">{f.money(ret && readOnly ? ret.grandTotal : sum.total)}</span>
        </div>
      </div>

      <UnableToPostDialog problems={problems} onClose={() => setProblems([])} />
      <PostConfirmDialog
        open={confirming}
        title={t('return.postTitle')}
        body={t('return.postBody')}
        facts={[
          { label: t('invoice.supplier'), value: supplier?.name ?? '' },
          { label: t('invoice.items'), value: String(lines.length) },
          { label: t('return.total'), value: f.money(sum.total) },
        ]}
        busy={post.isPending}
        onClose={() => setConfirming(false)}
        onConfirm={doPost}
      />
    </section>
  )
}
