// Sales invoice (Phase 4B): the buyer (a saved customer or a walk-in), date and branch, tax-inclusive or exclusive
// prices, the item grid at selling prices (search or scan), line and bill discounts, and totals. Save as a draft any
// time; posting takes payment (split methods, change, the rest on the customer's account), takes the stock out at
// average cost and raises the customer's balance. The server enforces the role's discount limit. Posted invoices are
// read-only and print as an A4 tax invoice.
import { ArrowLeft, ChevronDown, Printer, Save, Send, Trash2, UserRound } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useLocation, useNavigate, useParams } from 'react-router'
import { useBranches } from '@/core/settings/api'
import { useTaxSettings } from '@/core/settings/companySettingsApi'
import { isApiError } from '@/shared/api/client'
import { usePermission, useSession } from '@/shared/api/session'
import { errorMessage } from '@/shared/forms'
import { Button, ConfirmDialog, FormError, Skeleton, Spinner, useToast } from '@/shared/ui'
import { useDeleteSalesInvoice, usePostSalesInvoice, useSalesInvoice, useSaveSalesInvoice, type DiscountKind, type SalesInvoice } from '../api'
import { StatusPill } from '../components/common'
import { CustomerPickerModal } from '../components/CustomerPickerModal'
import { dateInput, today, useFormat } from '../components/format'
import { PostedDialog, UnableToPostDialog } from '../components/PurchaseDialogs'
import { PurchaseLinesGrid } from '../components/PurchaseLines'
import type { LineDraft } from '../components/purchaseLineDrafts'
import { lineFromSales, salesTotals, toSalesInput } from '../components/salesDrafts'
import { SalesPaymentDialog, type PaymentInput } from '../components/SalesPaymentDialog'
import { useProblemText } from '../components/problems'

type Buyer = { id: string; name: string } | null

export default function SalesInvoicePage() {
  const { id } = useParams()
  const invoice = useSalesInvoice(id)
  const { t } = useTranslation('inventory')
  if (id && invoice.isPending) return <Skeleton className="h-96 w-full rounded-xl" />
  if (id && invoice.isError) return <FormError message={errorMessage(t, invoice.error)} />
  return <SalesEditor key={invoice.data?.id ?? 'new'} invoice={invoice.data} />
}

function SalesEditor({ invoice }: { invoice?: SalesInvoice }) {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const location = useLocation()
  const toast = useToast()
  const f = useFormat()
  const session = useSession()
  const canPost = usePermission('sales.invoices.post')
  const branches = useBranches()
  const tax = useTaxSettings()
  const save = useSaveSalesInvoice()
  const post = usePostSalesInvoice()
  const remove = useDeleteSalesInvoice()
  const problemText = useProblemText()

  const readOnly = !!invoice && invoice.status !== 'Draft'
  const [buyer, setBuyer] = useState<Buyer>(invoice?.customerId ? { id: invoice.customerId, name: invoice.customerName } : null)
  const [walkInName, setWalkInName] = useState(invoice && !invoice.customerId && invoice.customerName !== WALK_IN ? invoice.customerName : '')
  const [date, setDate] = useState(dateInput(invoice?.date) || today())
  const [chosenBranch, setBranchId] = useState(invoice?.branchId ?? session?.branchId ?? '')
  const branchId = chosenBranch || (branches.data?.find((b) => b.isHeadOffice)?.id ?? branches.data?.[0]?.id ?? '')
  // Until chosen: the company's setting (shop prices usually include tax).
  const [chosenInclusive, setInclusive] = useState<boolean | null>(invoice?.pricesIncludeTax ?? null)
  const inclusive = chosenInclusive ?? tax.data?.pricesIncludeTax ?? true
  const [billKind, setBillKind] = useState<DiscountKind>(invoice?.billDiscountKind ?? 'Percent')
  const [billValue, setBillValue] = useState(invoice?.billDiscountValue ? String(invoice.billDiscountValue) : '')
  const [notes, setNotes] = useState(invoice?.notes ?? '')
  const [lines, setLines] = useState<LineDraft[]>(() => (invoice?.lines ?? []).map(lineFromSales))
  const [dirty, setDirty] = useState(false)
  const [picking, setPicking] = useState(false)
  // A new invoice is saved before taking payment and reopens at its own URL: the payment dialog opens there.
  const [paying, setPaying] = useState(() => (location.state as { pay?: boolean } | null)?.pay === true)
  const [problems, setProblems] = useState<string[]>([])
  const [lineErrors, setLineErrors] = useState<Record<number, Record<string, string>>>({})
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({})
  const [posted, setPosted] = useState<SalesInvoice | null>(null)
  const [deleting, setDeleting] = useState(false)

  const taxed = (tax.data?.taxMode ?? 'None') !== 'None'
  const sum = useMemo(() => salesTotals(lines, inclusive, { kind: billKind, value: billValue }), [lines, inclusive, billKind, billValue])
  const change = <T,>(setter: (v: T) => void) => (v: T) => {
    setter(v)
    setDirty(true)
  }

  const clientProblems = () => {
    const list: string[] = []
    if (!branchId) list.push(t('problems.branch'))
    if (lines.length === 0) list.push(t('problems.noLines'))
    lines.forEach((l, i) => {
      if (!(Number(l.quantity) > 0)) list.push(t('problems.lineQuantity', { line: i + 1 }))
      if (Number(l.rate) < 0) list.push(t('problems.lineSellingRate', { line: i + 1 }))
    })
    return list
  }

  const applyErrors = (error: unknown) => {
    if (!isApiError(error) || !error.problem.errors) return [errorMessage(t, error)]
    const header: Record<string, string> = {}
    const perLine: Record<number, Record<string, string>> = {}
    const texts: string[] = []
    for (const [field, messages] of Object.entries(error.problem.errors)) {
      const m = /^lines\[(\d+)\]\.(\w+)$/.exec(field)
      if (m) (perLine[Number(m[1])] ??= {})[m[2]] = messages[0]
      else header[field] = messages[0]
      texts.push(problemText(field, messages[0]))
    }
    setFieldErrors(header)
    setLineErrors(perLine)
    return texts
  }

  const request = () => ({
    id: invoice?.id,
    customerId: buyer?.id ?? null,
    customerName: buyer ? undefined : walkInName.trim() || undefined,
    date,
    branchId: branchId || undefined,
    pricesIncludeTax: inclusive,
    billDiscount: Number(billValue) > 0 ? { kind: billKind, value: Number(billValue) } : null,
    notes: notes || undefined,
    lines: lines.map(toSalesInput),
  })

  const saveDraft = async (quiet = false, thenPay = false) => {
    try {
      const saved = await save.mutateAsync(request())
      setDirty(false)
      setFieldErrors({})
      setLineErrors({})
      if (!quiet) toast.success(t('sales.saved', { number: saved.number }))
      if (!invoice) navigate(`/inventory/sales/${saved.id}`, { replace: true, state: { pay: thenPay } })
      return saved
    } catch (error) {
      const texts = applyErrors(error)
      if (!quiet) toast.error(texts[0] ?? errorMessage(t, error))
      else setProblems(texts)
      return null
    }
  }

  const startPost = async () => {
    const list = clientProblems()
    if (list.length) return setProblems(list)
    if (!invoice) return void (await saveDraft(true, true))
    const saved = dirty ? await saveDraft(true) : invoice
    if (saved) setPaying(true)
  }

  const doPost = (payments: PaymentInput[]) => {
    if (!invoice) return
    post.mutate(
      { id: invoice.id, payments },
      {
        onSuccess: (p) => {
          setPaying(false)
          setPosted(p)
        },
        onError: (error) => {
          setPaying(false)
          setProblems(applyErrors(error))
        },
      },
    )
  }

  // The saved figures once saved; the estimate while editing.
  const shown = invoice && !dirty
    ? { subtotal: invoice.subtotal, lineDiscount: invoice.lineDiscountTotal, billDiscount: invoice.billDiscountTotal, taxable: invoice.taxableTotal, tax: invoice.taxTotal, total: invoice.grandTotal }
    : sum
  const taxLabel = invoice?.interState ? t('totals.igst') : tax.data?.registeredTaxMode === 'IndiaGST' ? t('totals.gst') : t('totals.vat')
  const buyerName = buyer?.name ?? (walkInName.trim() || t('sales.walkIn'))

  return (
    <section className="space-y-4">
      <Link to="/inventory/sales" className="focus-ring inline-flex items-center gap-1.5 rounded text-[13px] text-muted hover:text-ink">
        <ArrowLeft size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
        {t('sales.back')}
      </Link>

      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-center gap-2">
          <h1 className="text-lg font-bold text-ink">{t('sales.invoiceTitle')}</h1>
          {invoice && <span className="text-[13px] text-muted" dir="ltr">{invoice.number}</span>}
          <StatusPill status={invoice?.status ?? 'Draft'} />
        </div>
        <div className="flex flex-wrap gap-2">
          {readOnly && invoice && (
            <Button variant="outline" onClick={() => navigate(`/inventory/sales/${invoice.id}/print`)}>
              <Printer size={15} strokeWidth={1.75} aria-hidden="true" />
              {t('sales.print')}
            </Button>
          )}
          {!readOnly && invoice && (
            <Button variant="ghost" onClick={() => setDeleting(true)} className="hover:text-red-600">
              <Trash2 size={15} strokeWidth={1.75} aria-hidden="true" />
              {t('invoice.deleteDraft')}
            </Button>
          )}
          {!readOnly && (
            <Button variant="outline" onClick={() => void saveDraft()} disabled={save.isPending}>
              {save.isPending ? <Spinner /> : <Save size={15} strokeWidth={1.75} aria-hidden="true" />}
              {t('invoice.saveDraft')}
            </Button>
          )}
          {!readOnly && canPost && (
            <Button onClick={() => void startPost()} disabled={save.isPending || post.isPending}>
              <Send size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
              {t('sales.takePayment')}
            </Button>
          )}
        </div>
      </div>
      {readOnly && <p className="rounded-lg border border-line bg-gray-50 px-3 py-2 text-xs text-muted">{t('sales.readOnlyNote')}</p>}

      <div className="rounded-xl border border-line bg-white p-5">
        <h2 className="mb-4 text-[13px] font-semibold text-ink">{t('sales.details')}</h2>
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <div className="sm:col-span-2">
            <p className="text-[13px] font-medium text-ink">{t('sales.customer')}</p>
            <button
              type="button"
              disabled={readOnly}
              onClick={() => setPicking(true)}
              aria-invalid={!!fieldErrors.customerId}
              className={`focus-ring mt-1.5 flex h-9 w-full items-center justify-between gap-2 rounded-lg border bg-white px-3 text-start text-[13px] disabled:bg-gray-50 ${fieldErrors.customerId ? 'border-red-400' : 'border-line hover:border-gray-300'}`}
            >
              <span className="flex min-w-0 items-center gap-2 text-ink">
                <UserRound size={15} strokeWidth={1.75} aria-hidden="true" className="shrink-0 text-muted" />
                <span className="truncate">{buyer ? buyer.name : readOnly ? buyerName : t('sales.walkIn')}</span>
              </span>
              {!readOnly && <ChevronDown size={15} aria-hidden="true" className="text-muted" />}
            </button>
            {fieldErrors.customerId && <p className="mt-1 text-xs text-red-600">{fieldErrors.customerId}</p>}
            {readOnly && invoice?.customerTaxNumber && <p className="mt-1 text-xs text-muted" dir="ltr">{invoice.customerTaxNumber}</p>}
          </div>
          {!buyer && !readOnly && (
            <Field label={t('sales.walkInName')} error={fieldErrors.customerName}>
              <input value={walkInName} onChange={(e) => change(setWalkInName)(e.target.value)} maxLength={200} placeholder={t('optional')} className={inputClass(!!fieldErrors.customerName)} />
            </Field>
          )}
          <Field label={`${t('sales.date')} *`}>
            <input type="date" value={date} onChange={(e) => change(setDate)(e.target.value)} disabled={readOnly} className={inputClass(false)} />
          </Field>
          <Field label={`${t('sales.branch')} *`} error={fieldErrors.branchId}>
            <select value={branchId} onChange={(e) => change(setBranchId)(e.target.value)} disabled={readOnly || !!invoice} className={inputClass(!!fieldErrors.branchId)}>
              {branches.data?.filter((b) => b.status === 'Active').map((b) => (
                <option key={b.id} value={b.id}>{b.name}</option>
              ))}
            </select>
          </Field>
          {taxed && (
            <div className="sm:col-span-2">
              <p className="text-[13px] font-medium text-ink">{t('sales.priceIs')}</p>
              <div role="radiogroup" aria-label={t('sales.priceIs')} className="mt-1.5 inline-flex rounded-lg bg-gray-100 p-1">
                {[false, true].map((incl) => (
                  <button
                    key={String(incl)}
                    type="button"
                    role="radio"
                    aria-checked={inclusive === incl}
                    disabled={readOnly}
                    onClick={() => change(setInclusive)(incl)}
                    className={`focus-ring h-7 rounded-md px-3 text-xs font-medium ${inclusive === incl ? 'bg-white text-ink shadow-sm' : 'text-muted'}`}
                  >
                    {incl ? t('invoice.taxInclusive') : t('invoice.taxExclusive')}
                  </button>
                ))}
              </div>
            </div>
          )}
          <Field label={t('invoice.notes')} className="sm:col-span-2">
            <input value={notes} onChange={(e) => change(setNotes)(e.target.value)} disabled={readOnly} maxLength={1000} className={inputClass(false)} />
          </Field>
        </div>
      </div>

      <div className="rounded-xl border border-line bg-white">
        <div className="border-b border-line px-5 py-3">
          <h2 className="text-[13px] font-semibold text-ink">{t('invoice.items')}</h2>
        </div>
        <PurchaseLinesGrid
          lines={lines}
          onChange={change(setLines)}
          readOnly={readOnly}
          inclusive={inclusive}
          taxed={taxed}
          defaultRate={tax.data?.defaultTaxRate ?? 0}
          allowedRates={tax.data?.allowedRates ?? [0]}
          branchId={branchId || null}
          lineErrors={lineErrors}
          priceBy="selling"
          showAvailable
        />
      </div>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-[1fr_340px]">
        <div className="space-y-4">
          <div className="rounded-xl border border-line bg-white p-5">
            <h2 className="mb-3 text-[13px] font-semibold text-ink">{t('sales.billDiscount')}</h2>
            <div className="flex max-w-xs">
              <input
                type="number"
                inputMode="decimal"
                min="0"
                step="any"
                dir="ltr"
                value={billValue}
                onChange={(e) => change(setBillValue)(e.target.value)}
                disabled={readOnly}
                aria-label={t('sales.billDiscount')}
                aria-invalid={!!fieldErrors.billDiscount}
                className={`focus-ring h-9 w-full rounded-s-lg border px-3 text-end text-[13px] tabular-nums disabled:bg-gray-50 ${fieldErrors.billDiscount ? 'border-red-400' : 'border-line'}`}
              />
              <select
                value={billKind}
                onChange={(e) => change(setBillKind)(e.target.value as DiscountKind)}
                disabled={readOnly}
                aria-label={t('lines.discountKind')}
                className="focus-ring h-9 rounded-e-lg border border-s-0 border-line bg-gray-50 px-2 text-[13px]"
              >
                <option value="Percent">%</option>
                <option value="Amount">{f.currency}</option>
              </select>
            </div>
            {fieldErrors.billDiscount && <p className="mt-1 text-xs text-red-600">{fieldErrors.billDiscount}</p>}
          </div>
          {readOnly && invoice && invoice.payments.length > 0 && (
            <div className="rounded-xl border border-line bg-white p-5">
              <h2 className="mb-3 text-[13px] font-semibold text-ink">{t('sales.payments')}</h2>
              <dl className="space-y-1.5 text-[13px]">
                {invoice.payments.map((p, i) => (
                  <Row key={i} label={p.reference ? `${p.methodName} · ${p.reference}` : p.methodName} value={f.money(p.amount)} />
                ))}
              </dl>
            </div>
          )}
        </div>
        <dl className="h-fit space-y-1.5 rounded-xl border border-line bg-white p-5 text-[13px]">
          <Row label={t('totals.subtotal')} value={f.money(shown.subtotal)} />
          {shown.lineDiscount > 0 && <Row label={t('totals.discount')} value={`− ${f.money(shown.lineDiscount)}`} />}
          {shown.billDiscount > 0 && <Row label={t('sales.billDiscount')} value={`− ${f.money(shown.billDiscount)}`} />}
          {taxed && <Row label={t('totals.taxable')} value={f.money(shown.taxable)} />}
          {taxed && <Row label={taxLabel} value={f.money(shown.tax)} />}
          <div className="border-t border-line pt-2">
            <Row label={t('totals.grandTotal')} value={f.money(shown.total)} strong />
          </div>
          {readOnly && invoice && (
            <>
              <Row label={t('sales.paid')} value={f.money(invoice.amountPaid)} />
              {invoice.balanceDue > 0 && <Row label={t('sales.balanceDue')} value={f.money(invoice.balanceDue)} strong />}
            </>
          )}
          {!readOnly && <p className="pt-1 text-[11px] text-muted">{t('totals.estimateNote')}</p>}
        </dl>
      </div>

      <CustomerPickerModal
        open={picking}
        onClose={() => setPicking(false)}
        onPick={(c) => (change(setBuyer)({ id: c.id, name: c.name }), setFieldErrors((e) => ({ ...e, customerId: '' })))}
        onWalkIn={() => change(setBuyer)(null)}
      />
      <UnableToPostDialog problems={problems} onClose={() => setProblems([])} />
      {paying && invoice && (
        <SalesPaymentDialog
          open
          total={invoice.grandTotal}
          customerName={buyerName}
          walkIn={!invoice.customerId}
          busy={post.isPending}
          onClose={() => setPaying(false)}
          onPost={doPost}
        />
      )}
      <PostedDialog
        open={!!posted}
        title={t('post.postedTitle', { number: posted?.number ?? '' })}
        message={t('sales.postedOk')}
        facts={posted ? [
          { label: t('sales.customer'), value: posted.customerName },
          { label: t('totals.grandTotal'), value: f.money(posted.grandTotal) },
          { label: t('sales.paid'), value: f.money(posted.amountPaid) },
          { label: t('sales.balanceDue'), value: f.money(posted.balanceDue) },
        ] : []}
        note={posted?.negativeStockItems.length ? t('sales.negativeStock', { count: posted.negativeStockItems.length }) : t('sales.postedNote')}
        onClose={() => setPosted(null)}
        actions={
          <>
            <Button variant="outline" onClick={() => posted && navigate(`/inventory/sales/${posted.id}/print`)}>
              <Printer size={15} strokeWidth={1.75} aria-hidden="true" />
              {t('sales.print')}
            </Button>
            <Button onClick={() => navigate('/inventory/sales/new')}>{t('sales.newInvoice')}</Button>
          </>
        }
      />
      <ConfirmDialog
        open={deleting}
        danger
        title={t('invoice.deleteTitle')}
        body={t('invoice.deleteBody', { number: invoice?.number })}
        confirmLabel={t('invoice.deleteDraft')}
        busy={remove.isPending}
        onClose={() => setDeleting(false)}
        onConfirm={() => invoice && remove.mutate(invoice.id, { onSuccess: () => navigate('/inventory/sales', { replace: true }), onError: (e) => toast.error(errorMessage(t, e)) })}
      />
    </section>
  )
}

/** The server's name for an unnamed walk-in buyer (SalesInvoiceService.WalkInName). */
const WALK_IN = 'Walk-in customer'

const inputClass = (invalid: boolean) =>
  `focus-ring mt-1.5 h-9 w-full rounded-lg border bg-white px-3 text-[13px] text-ink disabled:bg-gray-50 disabled:text-muted ${invalid ? 'border-red-400' : 'border-line hover:border-gray-300'}`

function Field({ label, error, className = '', children }: { label: string; error?: string; className?: string; children: React.ReactNode }) {
  return (
    <label className={`block ${className}`}>
      <span className="text-[13px] font-medium text-ink">{label}</span>
      {children}
      {error && <span className="mt-1 block text-xs text-red-600">{error}</span>}
    </label>
  )
}

function Row({ label, value, strong }: { label: string; value: string; strong?: boolean }) {
  return (
    <div className={`flex justify-between gap-3 ${strong ? 'text-[15px] font-semibold text-ink' : 'text-muted'}`}>
      <dt>{label}</dt>
      <dd className="tabular-nums" dir="ltr">{value}</dd>
    </div>
  )
}
