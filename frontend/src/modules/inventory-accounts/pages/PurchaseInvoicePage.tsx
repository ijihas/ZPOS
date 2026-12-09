// Purchase invoice (Figma "Purchase Invoice"): supplier and invoice details, receiving branch, tax-inclusive or
// exclusive rates, the item grid (search or scan), totals and attachments. Save as a draft any time; posting checks
// everything ("Unable to Post Invoice"), asks for a review ("Post Purchase Invoice?"), warns about a duplicate supplier
// invoice number, then adds the stock and the supplier balance. Posted invoices are read-only.
import { ArrowLeft, Building2, ChevronDown, FileInput, Save, Send, Trash2 } from 'lucide-react'
import { useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useLocation, useNavigate, useParams } from 'react-router'
import { useBranches } from '@/core/settings/api'
import { useTaxSettings } from '@/core/settings/companySettingsApi'
import { isApiError } from '@/shared/api/client'
import { usePermission, useSession } from '@/shared/api/session'
import { errorMessage } from '@/shared/forms'
import { Button, ConfirmDialog, FormError, Skeleton, Spinner, useToast } from '@/shared/ui'
import {
  checkDuplicateInvoice,
  useDeletePurchaseInvoice,
  usePostPurchaseInvoice,
  usePurchaseInvoice,
  useSavePurchaseInvoice,
  type DuplicateInvoice,
  type OrderLineForImport,
  type PurchaseInvoice,
  type Supplier,
  type SupplierRef,
} from '../api'
import { StatusPill } from '../components/common'
import { dateInput, today, useFormat } from '../components/format'
import { AttachmentsPanel, DuplicateDialog, ImportOrderModal, PostConfirmDialog, PostedDialog, UnableToPostDialog } from '../components/PurchaseDialogs'
import { PurchaseLinesGrid } from '../components/PurchaseLines'
import { lineFromImport, lineFromSaved, toInput, totals, type LineDraft } from '../components/purchaseLineDrafts'
import { SupplierPickerModal } from '../components/SupplierDialogs'
import { useProblemText } from '../components/problems'

export default function PurchaseInvoicePage() {
  const { id } = useParams()
  const invoice = usePurchaseInvoice(id)
  const { t } = useTranslation('inventory')
  if (id && invoice.isPending) return <Skeleton className="h-96 w-full rounded-xl" />
  if (id && invoice.isError) return <FormError message={errorMessage(t, invoice.error)} />
  return <InvoiceEditor key={invoice.data?.id ?? 'new'} invoice={invoice.data} />
}

function InvoiceEditor({ invoice }: { invoice?: PurchaseInvoice }) {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const location = useLocation()
  const toast = useToast()
  const f = useFormat()
  const session = useSession()
  const canPost = usePermission('inventory.purchases.post')
  const branches = useBranches()
  const tax = useTaxSettings()
  const save = useSavePurchaseInvoice()
  const post = usePostPurchaseInvoice()
  const remove = useDeletePurchaseInvoice()
  const problemText = useProblemText()

  const readOnly = !!invoice && invoice.status !== 'Draft'
  const [supplier, setSupplier] = useState<SupplierRef | null>(invoice?.supplier ?? null)
  const [number, setNumber] = useState(invoice?.supplierInvoiceNumber ?? '')
  const [supplierDate, setSupplierDate] = useState(dateInput(invoice?.supplierInvoiceDate) || today())
  const [postingDate, setPostingDate] = useState(dateInput(invoice?.date) || today())
  const [chosenBranch, setBranchId] = useState(invoice?.branchId ?? session?.branchId ?? '')
  // Until one is chosen: the head office (or the first branch).
  const branchId = chosenBranch || (branches.data?.find((b) => b.isHeadOffice)?.id ?? branches.data?.[0]?.id ?? '')
  const [inclusive, setInclusive] = useState(invoice?.pricesIncludeTax ?? false)
  const [notes, setNotes] = useState(invoice?.notes ?? '')
  const [orderId, setOrderId] = useState<string | null>(invoice?.purchaseOrderId ?? null)
  const [lines, setLines] = useState<LineDraft[]>(() => (invoice?.lines ?? []).map((l) => lineFromSaved(l)))
  const [dirty, setDirty] = useState(false)
  const [pickingSupplier, setPickingSupplier] = useState(false)
  const [importing, setImporting] = useState(false)
  // A new invoice is saved before posting and reopens at its own URL: the confirmation opens there.
  const [confirming, setConfirming] = useState(() => (location.state as { confirmPost?: boolean } | null)?.confirmPost === true)
  const [duplicate, setDuplicate] = useState<DuplicateInvoice | null>(null)
  const [foundDuplicate, setLiveDuplicate] = useState<DuplicateInvoice | null>(invoice?.duplicateOf ?? null)
  const [problems, setProblems] = useState<string[]>([])
  const [lineErrors, setLineErrors] = useState<Record<number, Record<string, string>>>({})
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({})
  const [posted, setPosted] = useState<PurchaseInvoice | null>(null)
  const [deleting, setDeleting] = useState(false)

  const taxed = (tax.data?.taxMode ?? 'None') !== 'None'
  const sum = useMemo(() => totals(lines, inclusive), [lines, inclusive])
  const change = <T,>(setter: (v: T) => void) => (v: T) => {
    setter(v)
    setDirty(true)
  }


  // Possible duplicate while typing (Figma "Possible Duplicate Invoice").
  useEffect(() => {
    if (readOnly || !supplier || !number.trim()) return
    const timer = setTimeout(() => {
      checkDuplicateInvoice(supplier.id, number.trim(), invoice?.id).then((r) => setLiveDuplicate(r.duplicate)).catch(() => undefined)
    }, 400)
    return () => clearTimeout(timer)
  }, [supplier, number, invoice?.id, readOnly])

  /** Everything the server would refuse on posting, checked here first. */
  const clientProblems = () => {
    const list: string[] = []
    if (!supplier) list.push(t('problems.supplier'))
    if (!number.trim()) list.push(t('problems.supplierInvoiceNumber'))
    if (!supplierDate) list.push(t('problems.supplierInvoiceDate'))
    if (!postingDate) list.push(t('problems.postingDate'))
    if (!branchId) list.push(t('problems.branch'))
    if (lines.length === 0) list.push(t('problems.noLines'))
    lines.forEach((l, i) => {
      if (!(Number(l.quantity) > 0)) list.push(t('problems.lineQuantity', { line: i + 1 }))
      if (Number(l.rate) < 0) list.push(t('problems.lineRate', { line: i + 1 }))
    })
    return list
  }

  /** Splits server field errors into header fields and per-line cells; returns readable problems. */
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
    supplierId: supplier?.id ?? '',
    supplierInvoiceNumber: number,
    supplierInvoiceDate: supplierDate,
    date: postingDate,
    branchId: branchId || undefined,
    pricesIncludeTax: inclusive,
    purchaseOrderId: orderId,
    notes: notes || undefined,
    lines: lines.map(toInput),
  })

  const saveDraft = async (quiet = false, thenPost = false) => {
    if (!supplier) {
      setFieldErrors({ supplierId: t('problems.supplier') })
      return null
    }
    try {
      const saved = await save.mutateAsync(request())
      setDirty(false)
      setFieldErrors({})
      setLineErrors({})
      if (!quiet) toast.success(t('invoice.saved', { number: saved.number }))
      if (!invoice) navigate(`/inventory/purchases/invoices/${saved.id}`, { replace: true, state: { confirmPost: thenPost } })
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
    if (saved) setConfirming(true)
  }

  const doPost = (confirmDuplicate = false) => {
    const target = invoice?.id
    if (!target) return
    post.mutate(
      { id: target, confirmDuplicate },
      {
        onSuccess: (p) => {
          setConfirming(false)
          setDuplicate(null)
          setPosted(p)
        },
        onError: (error) => {
          setConfirming(false)
          if (isApiError(error) && error.code === 'purchase.duplicate_invoice') {
            const a = (error.problem as { args?: Record<string, unknown> }).args ?? {}
            setDuplicate({ id: String(a.invoiceId), number: String(a.number), date: String(a.date), grandTotal: Number(a.grandTotal), status: 'Posted' })
          } else setProblems(applyErrors(error))
        },
      },
    )
  }

  /** Open order quantities become lines; existing lines stay (Figma: "Existing invoice lines will be retained"). */
  const importOrder = (id: string, imported: OrderLineForImport[]) => {
    setOrderId(id)
    setDirty(true)
    setLines((current) => [...current.filter((l) => !imported.some((i) => i.purchaseOrderLineId === l.purchaseOrderLineId)), ...imported.map(lineFromImport)])
    toast.success(t('import.done', { count: imported.length }))
  }

  const liveDuplicate = readOnly || !supplier || !number.trim() ? null : foundDuplicate
  const supplierName = supplier?.name ?? ''
  const branchName = branches.data?.find((b) => b.id === branchId)?.name ?? ''
  const facts = [
    { label: t('invoice.supplier'), value: supplierName },
    { label: t('invoice.supplierInvoice'), value: number },
    { label: t('invoice.items'), value: String(lines.length) },
    { label: t('invoice.totalQuantity'), value: f.qty(sum.quantity) },
    { label: t('invoice.grandTotal'), value: f.money(invoice && !dirty ? invoice.grandTotal : sum.total) },
    { label: t('invoice.branch'), value: branchName },
  ]

  return (
    <section className="space-y-4">
      <Link to="/inventory/purchases" className="focus-ring inline-flex items-center gap-1.5 rounded text-[13px] text-muted hover:text-ink">
        <ArrowLeft size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
        {t('invoice.back')}
      </Link>

      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-center gap-2">
          <h1 className="text-lg font-bold text-ink">{t('invoice.title')}</h1>
          {invoice && <span className="text-[13px] text-muted" dir="ltr">{invoice.number}</span>}
          <StatusPill status={invoice?.status ?? 'Draft'} />
        </div>
        {!readOnly && (
          <div className="flex flex-wrap gap-2">
            {invoice && (
              <Button variant="ghost" onClick={() => setDeleting(true)} className="hover:text-red-600">
                <Trash2 size={15} strokeWidth={1.75} aria-hidden="true" />
                {t('invoice.deleteDraft')}
              </Button>
            )}
            <Button variant="outline" onClick={() => void saveDraft()} disabled={save.isPending}>
              {save.isPending ? <Spinner /> : <Save size={15} strokeWidth={1.75} aria-hidden="true" />}
              {t('invoice.saveDraft')}
            </Button>
            {canPost && (
              <Button onClick={() => void startPost()} disabled={save.isPending || post.isPending}>
                <Send size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
                {t('invoice.post')}
              </Button>
            )}
          </div>
        )}
      </div>
      {readOnly && <p className="rounded-lg border border-line bg-gray-50 px-3 py-2 text-xs text-muted">{t('invoice.readOnlyNote')}</p>}

      <div className="rounded-xl border border-line bg-white p-5">
        <h2 className="mb-4 text-[13px] font-semibold text-ink">{t('invoice.details')}</h2>
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <div className="sm:col-span-2">
            <p className="text-[13px] font-medium text-ink">{t('invoice.supplier')} *</p>
            <button
              type="button"
              disabled={readOnly}
              onClick={() => setPickingSupplier(true)}
              aria-invalid={!!fieldErrors.supplierId}
              className={`focus-ring mt-1.5 flex h-9 w-full items-center justify-between gap-2 rounded-lg border bg-white px-3 text-start text-[13px] disabled:bg-gray-50 ${fieldErrors.supplierId ? 'border-red-400' : 'border-line hover:border-gray-300'}`}
            >
              <span className={`flex min-w-0 items-center gap-2 ${supplier ? 'text-ink' : 'text-muted'}`}>
                <Building2 size={15} strokeWidth={1.75} aria-hidden="true" className="shrink-0 text-muted" />
                <span className="truncate">{supplier ? `${supplier.name} · ${supplier.code}` : t('invoice.chooseSupplier')}</span>
              </span>
              {!readOnly && <ChevronDown size={15} aria-hidden="true" className="text-muted" />}
            </button>
            {fieldErrors.supplierId && <p className="mt-1 text-xs text-red-600">{fieldErrors.supplierId}</p>}
          </div>
          <Field label={`${t('invoice.supplierInvoiceNumber')} *`} error={fieldErrors.supplierInvoiceNumber}>
            <input value={number} onChange={(e) => change(setNumber)(e.target.value)} disabled={readOnly} dir="ltr" maxLength={64} className={inputClass(!!fieldErrors.supplierInvoiceNumber)} />
          </Field>
          <Field label={`${t('invoice.supplierInvoiceDate')} *`}>
            <input type="date" value={supplierDate} onChange={(e) => change(setSupplierDate)(e.target.value)} disabled={readOnly} className={inputClass(false)} />
          </Field>
          <Field label={`${t('invoice.postingDate')} *`}>
            <input type="date" value={postingDate} onChange={(e) => change(setPostingDate)(e.target.value)} disabled={readOnly} className={inputClass(false)} />
          </Field>
          <Field label={`${t('invoice.branch')} *`} error={fieldErrors.branchId}>
            <select value={branchId} onChange={(e) => change(setBranchId)(e.target.value)} disabled={readOnly || !!invoice} className={inputClass(!!fieldErrors.branchId)}>
              {branches.data?.filter((b) => b.status === 'Active').map((b) => (
                <option key={b.id} value={b.id}>
                  {b.name}
                </option>
              ))}
            </select>
          </Field>
          {taxed && (
            <div className="sm:col-span-2">
              <p className="text-[13px] font-medium text-ink">{t('invoice.rateIs')}</p>
              <div role="radiogroup" aria-label={t('invoice.rateIs')} className="mt-1.5 inline-flex rounded-lg bg-gray-100 p-1">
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
        {liveDuplicate && !readOnly && (
          <p role="status" className="mt-3 rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-xs text-amber-800">
            {t('invoice.possibleDuplicate', { number: liveDuplicate.number, date: f.date(liveDuplicate.date), amount: f.money(liveDuplicate.grandTotal) })}
          </p>
        )}
      </div>

      <div className="rounded-xl border border-line bg-white">
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-line px-5 py-3">
          <h2 className="text-[13px] font-semibold text-ink">
            {t('invoice.items')}
            {invoice?.purchaseOrderNumber && <span className="ms-2 text-xs font-normal text-muted">{t('invoice.fromOrder', { number: invoice.purchaseOrderNumber })}</span>}
          </h2>
          {!readOnly && (
            <Button size="sm" variant="outline" onClick={() => (supplier ? setImporting(true) : setFieldErrors({ supplierId: t('problems.supplier') }))}>
              <FileInput size={14} strokeWidth={1.75} aria-hidden="true" />
              {t('invoice.importOrder')}
            </Button>
          )}
        </div>
        <PurchaseLinesGrid
          lines={lines}
          onChange={change(setLines)}
          readOnly={readOnly}
          inclusive={inclusive}
          showFreeQuantity
          taxed={taxed}
          defaultRate={tax.data?.defaultTaxRate ?? 0}
          allowedRates={tax.data?.allowedRates ?? [0]}
          branchId={branchId || null}
          lineErrors={lineErrors}
        />
      </div>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-[1fr_340px]">
        <div className="rounded-xl border border-line bg-white p-5">
          <h2 className="mb-3 text-[13px] font-semibold text-ink">{t('attachments.title', { count: invoice?.attachmentCount ?? 0 })}</h2>
          <AttachmentsPanel documentType="purchase_invoice" documentId={invoice?.id} readOnly={false} />
        </div>
        <dl className="h-fit space-y-1.5 rounded-xl border border-line bg-white p-5 text-[13px]">
          <Row label={t('totals.subtotal')} value={f.money(sum.subtotal)} />
          {sum.discount > 0 && <Row label={t('totals.discount')} value={`− ${f.money(sum.discount)}`} />}
          {taxed && <Row label={t('totals.taxable')} value={f.money(sum.taxable)} />}
          {taxed && <Row label={invoice?.interState ? t('totals.igst') : tax.data?.registeredTaxMode === 'IndiaGST' ? t('totals.gst') : t('totals.vat')} value={f.money(sum.tax)} />}
          <div className="border-t border-line pt-2">
            <Row label={t('totals.grandTotal')} value={f.money(sum.total)} strong />
          </div>
          {invoice?.dueDate && <p className="pt-1 text-xs text-muted">{t('invoice.dueOn', { date: f.date(invoice.dueDate) })}</p>}
          {!readOnly && <p className="pt-1 text-[11px] text-muted">{t('totals.estimateNote')}</p>}
        </dl>
      </div>

      <SupplierPickerModal open={pickingSupplier} onClose={() => setPickingSupplier(false)} onPick={(s: Supplier) => (change(setSupplier)(s), setFieldErrors((e) => ({ ...e, supplierId: '' })))} />
      <ImportOrderModal open={importing} supplierId={supplier?.id ?? null} onClose={() => setImporting(false)} onImport={importOrder} />
      <UnableToPostDialog problems={problems} onClose={() => setProblems([])} />
      <PostConfirmDialog
        open={confirming}
        title={t('post.title')}
        body={t('post.body')}
        facts={facts}
        busy={post.isPending}
        onClose={() => setConfirming(false)}
        onConfirm={() => doPost(false)}
      />
      <DuplicateDialog duplicate={duplicate} supplierName={supplierName} number={number} busy={post.isPending} onClose={() => setDuplicate(null)} onPostAnyway={() => doPost(true)} />
      <PostedDialog
        open={!!posted}
        title={t('post.postedTitle', { number: posted?.number ?? '' })}
        facts={posted ? [
          { label: t('invoice.supplier'), value: posted.supplier.name },
          { label: t('invoice.supplierInvoice'), value: posted.supplierInvoiceNumber },
          { label: t('invoice.postingDate'), value: f.date(posted.date) },
          { label: t('invoice.grandTotal'), value: f.money(posted.grandTotal) },
        ] : []}
        note={t('post.postedNote')}
        onClose={() => setPosted(null)}
        actions={
          <>
            <Button variant="outline" onClick={() => setPosted(null)}>{t('post.viewInvoice')}</Button>
            <Button onClick={() => navigate('/inventory/purchases/invoices/new')}>{t('post.newInvoice')}</Button>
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
        onConfirm={() => invoice && remove.mutate(invoice.id, { onSuccess: () => navigate('/inventory/purchases', { replace: true }), onError: (e) => toast.error(errorMessage(t, e)) })}
      />
    </section>
  )
}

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
      <dd className="tabular-nums" dir="ltr">
        {value}
      </dd>
    </div>
  )
}
