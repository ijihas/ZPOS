// A4 tax invoice for a sales invoice: seller (company, branch, tax number), buyer, lines with HSN/SAC, the per-rate tax
// summary (CGST/SGST halves, IGST or VAT), totals and payments. Print or save as PDF from the browser; the app shell
// and the buttons are hidden when printing. Drafts print with a "Draft" mark.
import { ArrowLeft, Printer } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router'
import { useCurrentCompany } from '@/core/dashboard/hooks/useDashboard'
import { useBranches } from '@/core/settings/api'
import { useTaxSettings } from '@/core/settings/companySettingsApi'
import { errorMessage } from '@/shared/forms'
import { Button, FormError, Skeleton } from '@/shared/ui'
import { useSalesInvoice } from '../api'
import { useFormat } from '../components/format'

export default function SalesInvoicePrintPage() {
  const { id } = useParams()
  const { t } = useTranslation('inventory')
  const f = useFormat()
  const invoice = useSalesInvoice(id)
  const company = useCurrentCompany().data
  const branches = useBranches()
  const tax = useTaxSettings().data
  if (invoice.isPending) return <Skeleton className="h-96 w-full rounded-xl" />
  if (invoice.isError) return <FormError message={errorMessage(t, invoice.error)} />

  const s = invoice.data
  const branch = branches.data?.find((b) => b.id === s.branchId)
  const gst = tax?.registeredTaxMode === 'IndiaGST'
  const taxed = s.taxTotal > 0 || (tax?.taxMode ?? 'None') !== 'None'
  const taxNo = tax?.taxNumberLabel ?? t('print.taxNo')
  const th = 'border-b border-gray-300 px-2 py-1.5 text-start font-semibold'
  const td = 'border-b border-gray-200 px-2 py-1.5 align-top'

  return (
    <section>
      <style>{'@page { size: A4; margin: 12mm }'}</style>
      <div className="mb-4 flex items-center justify-between print:hidden">
        <Link to={`/inventory/sales/${s.id}`} className="focus-ring inline-flex items-center gap-1.5 rounded text-[13px] text-muted hover:text-ink">
          <ArrowLeft size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
          {t('print.back')}
        </Link>
        <Button onClick={() => window.print()}>
          <Printer size={15} strokeWidth={1.75} aria-hidden="true" />
          {t('sales.print')}
        </Button>
      </div>

      <article className="mx-auto max-w-[210mm] bg-white p-8 text-[12px] text-ink shadow-sm ring-1 ring-line print:max-w-none print:p-0 print:shadow-none print:ring-0">
        <header className="flex items-start justify-between gap-6 border-b-2 border-ink pb-4">
          <div className="flex gap-3">
            {company?.logoUrl && <img src={company.logoUrl} alt="" className="h-14 w-14 object-contain" />}
            <div>
              <p className="text-lg font-bold">{company?.name}</p>
              {branch && <p className="text-muted">{branch.name}</p>}
              {(branch?.address ?? company?.address) && <p className="whitespace-pre-line text-muted">{branch?.address ?? company?.address}</p>}
              {branch?.phone && <p className="text-muted" dir="ltr">{branch.phone}</p>}
              {tax?.taxRegistrationNo && <p className="mt-1 font-medium">{taxNo}: <span dir="ltr">{tax.taxRegistrationNo}</span></p>}
            </div>
          </div>
          <div className="text-end">
            <p className="text-xl font-bold uppercase tracking-wide">{taxed ? t('print.taxInvoice') : t('print.invoice')}</p>
            {s.status !== 'Posted' && <p className="mt-1 inline-block rounded border border-amber-500 px-2 text-xs font-semibold text-amber-700">{t(`status.${s.status}`)}</p>}
            <dl className="mt-2 space-y-0.5">
              <div><dt className="inline text-muted">{t('print.number')}: </dt><dd className="inline font-semibold" dir="ltr">{s.number}</dd></div>
              <div><dt className="inline text-muted">{t('sales.date')}: </dt><dd className="inline">{f.date(s.date)}</dd></div>
            </dl>
          </div>
        </header>

        <div className="mt-4 grid grid-cols-2 gap-6">
          <div>
            <p className="text-[11px] font-semibold uppercase text-muted">{t('print.billTo')}</p>
            <p className="mt-1 font-semibold">{s.customerName}</p>
            {s.customerPhone && <p dir="ltr" className="text-muted">{s.customerPhone}</p>}
            {s.customerTaxNumber && <p>{taxNo}: <span dir="ltr">{s.customerTaxNumber}</span></p>}
          </div>
          {gst && s.customerStateCode && (
            <div className="text-end">
              <p className="text-[11px] font-semibold uppercase text-muted">{t('print.placeOfSupply')}</p>
              <p className="mt-1" dir="ltr">{s.customerStateCode}</p>
            </div>
          )}
        </div>

        <table className="mt-5 w-full border-collapse">
          <thead className="bg-gray-100">
            <tr>
              <th className={th}>#</th>
              <th className={th}>{t('lines.product')}</th>
              {gst && <th className={th}>{t('print.hsn')}</th>}
              <th className={`${th} text-end`}>{t('lines.quantity')}</th>
              <th className={`${th} text-end`}>{t('lines.rate')}</th>
              <th className={`${th} text-end`}>{t('lines.discount')}</th>
              {taxed && <th className={`${th} text-end`}>{t('totals.taxable')}</th>}
              {taxed && <th className={`${th} text-end`}>{t('lines.taxRate')}</th>}
              <th className={`${th} text-end`}>{t('lines.total')}</th>
            </tr>
          </thead>
          <tbody>
            {s.lines.map((l) => (
              <tr key={l.id}>
                <td className={td}>{l.lineNo}</td>
                <td className={td}>
                  {l.itemName}
                  {l.itemNameAr && <span className="block text-muted" dir="rtl">{l.itemNameAr}</span>}
                </td>
                {gst && <td className={td} dir="ltr">{l.hsnSac ?? ''}</td>}
                <td className={`${td} text-end tabular-nums`} dir="ltr">{f.qty(l.quantity)} {l.unit}</td>
                <td className={`${td} text-end tabular-nums`} dir="ltr">{f.cost(l.rate)}</td>
                <td className={`${td} text-end tabular-nums`} dir="ltr">{l.discountAmount + l.billDiscountShare > 0 ? f.cost(l.discountAmount + l.billDiscountShare) : '—'}</td>
                {taxed && <td className={`${td} text-end tabular-nums`} dir="ltr">{f.cost(l.taxable)}</td>}
                {taxed && <td className={`${td} text-end tabular-nums`} dir="ltr">{l.taxRate}%</td>}
                <td className={`${td} text-end font-medium tabular-nums`} dir="ltr">{f.cost(l.total)}</td>
              </tr>
            ))}
          </tbody>
        </table>

        <div className="mt-5 grid grid-cols-[1fr_260px] gap-6">
          <div>
            {taxed && s.taxSummary.length > 0 && (
              <table className="w-full border-collapse text-[11px]">
                <thead className="bg-gray-100">
                  <tr>
                    <th className={th}>{t('lines.taxRate')}</th>
                    <th className={`${th} text-end`}>{t('totals.taxable')}</th>
                    {gst && !s.interState && <th className={`${th} text-end`}>{t('print.cgst')}</th>}
                    {gst && !s.interState && <th className={`${th} text-end`}>{t('print.sgst')}</th>}
                    {gst && s.interState && <th className={`${th} text-end`}>{t('totals.igst')}</th>}
                    {!gst && <th className={`${th} text-end`}>{t('totals.vat')}</th>}
                  </tr>
                </thead>
                <tbody>
                  {s.taxSummary.map((r) => (
                    <tr key={r.rate}>
                      <td className={td} dir="ltr">{r.rate}%</td>
                      <td className={`${td} text-end tabular-nums`} dir="ltr">{f.cost(r.taxable)}</td>
                      {gst && !s.interState && <td className={`${td} text-end tabular-nums`} dir="ltr">{f.cost(r.cgst)}</td>}
                      {gst && !s.interState && <td className={`${td} text-end tabular-nums`} dir="ltr">{f.cost(r.sgst)}</td>}
                      {gst && s.interState && <td className={`${td} text-end tabular-nums`} dir="ltr">{f.cost(r.igst)}</td>}
                      {!gst && <td className={`${td} text-end tabular-nums`} dir="ltr">{f.cost(r.vat)}</td>}
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
            {s.notes && <p className="mt-3 whitespace-pre-line text-muted">{s.notes}</p>}
            {s.pricesIncludeTax && taxed && <p className="mt-2 text-[11px] text-muted">{t('print.pricesIncludeTax')}</p>}
          </div>
          <dl className="space-y-1">
            <Line label={t('totals.subtotal')} value={f.money(s.subtotal)} />
            {s.lineDiscountTotal + s.billDiscountTotal > 0 && <Line label={t('totals.discount')} value={`− ${f.money(s.lineDiscountTotal + s.billDiscountTotal)}`} />}
            {taxed && <Line label={t('totals.taxable')} value={f.money(s.taxableTotal)} />}
            {taxed && <Line label={t('reports.tax')} value={f.money(s.taxTotal)} />}
            <div className="border-t-2 border-ink pt-1">
              <Line label={t('totals.grandTotal')} value={f.money(s.grandTotal)} strong />
            </div>
            {s.payments.map((p, i) => <Line key={i} label={p.reference ? `${p.methodName} (${p.reference})` : p.methodName} value={f.money(p.amount)} />)}
            {s.balanceDue > 0 && <Line label={t('sales.balanceDue')} value={f.money(s.balanceDue)} strong />}
          </dl>
        </div>

        <footer className="mt-10 flex justify-between border-t border-gray-300 pt-3 text-[11px] text-muted">
          <span>{t('print.thanks')}</span>
          <span>{t('print.signature', { company: company?.name ?? '' })}</span>
        </footer>
      </article>
    </section>
  )
}

function Line({ label, value, strong }: { label: string; value: string; strong?: boolean }) {
  return (
    <div className={`flex justify-between gap-3 ${strong ? 'text-[14px] font-bold' : ''}`}>
      <dt>{label}</dt>
      <dd className="tabular-nums" dir="ltr">{value}</dd>
    </div>
  )
}
