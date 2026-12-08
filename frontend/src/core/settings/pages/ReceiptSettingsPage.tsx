// Receipt settings (spec 5.8): header and footer text, logo, tax breakdown and bilingual (English + Arabic) receipts,
// with a live 80 mm preview. The sample bill is taxed by the server with the company's saved tax rules.
import { zodResolver } from '@hookform/resolvers/zod'
import { useMemo } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import {
  useCompanyProfile,
  useNumberingRules,
  useReceiptSettings,
  useTaxPreview,
  useTaxSettings,
  useUpdateReceiptSettings,
  type CompanyProfile,
  type ReceiptSettings,
  type TaxCalculation,
} from '@/core/settings/companySettingsApi'
import i18n from '@/i18n'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { Button, Checkbox, FormError, PageHeader, Skeleton, Spinner, useToast } from '@/shared/ui'
import { formatMoney } from '@/shared/utils/format'

const schema = z.object({
  header: z.string().max(500, 'validation.tooLong'),
  footer: z.string().max(500, 'validation.tooLong'),
  showLogo: z.boolean(),
  showTaxBreakdown: z.boolean(),
  bilingual: z.boolean(),
})

type Values = z.infer<typeof schema>

const toValues = (s: ReceiptSettings): Values => ({
  header: s.header ?? '',
  footer: s.footer ?? '',
  showLogo: s.showLogo,
  showTaxBreakdown: s.showTaxBreakdown,
  bilingual: s.bilingual,
})

/** The sample bill shown in the preview: two lines at the default rate. */
const SAMPLE = [
  { key: 'sample1', quantity: 3, unitPrice: 40 },
  { key: 'sample2', quantity: 1, unitPrice: 250 },
]

export default function ReceiptSettingsPage() {
  const { t } = useTranslation('settings')
  const receipt = useReceiptSettings()

  return (
    <section>
      <PageHeader title={t('receipt.title')} description={t('receipt.description')} />
      {receipt.isPending ? (
        <Skeleton className="h-72 w-full rounded-xl" />
      ) : receipt.isError ? (
        <FormError message={errorMessage(t, receipt.error)} />
      ) : (
        <ReceiptForm settings={receipt.data} />
      )}
    </section>
  )
}

function ReceiptForm({ settings }: { settings: ReceiptSettings }) {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const save = useUpdateReceiptSettings()
  const { register, handleSubmit, formState, setError, control, reset } = useForm<Values>({ resolver: zodResolver(schema), values: toValues(settings) })
  const { errors, isDirty } = formState
  const values = useWatch({ control }) as Values

  const submit = handleSubmit((v) =>
    save.mutate(
      { header: v.header.trim() || null, footer: v.footer.trim() || null, showLogo: v.showLogo, showTaxBreakdown: v.showTaxBreakdown, bilingual: v.bilingual },
      {
        onSuccess: (saved) => {
          reset(toValues(saved))
          toast.success(t('receipt.saved'))
        },
        onError: (error) => applyServerErrors(error, setError, ['header', 'footer']),
      },
    ),
  )

  return (
    <div className="grid grid-cols-1 gap-5 lg:grid-cols-[1fr_340px]">
      <form onSubmit={submit} noValidate className="h-fit rounded-xl border border-line bg-white">
        <div className="space-y-4 p-5">
          <TextArea label={t('receipt.header')} hint={t('receipt.headerHint')} error={fieldError(t, errors.header)} {...register('header')} />
          <TextArea label={t('receipt.footer')} hint={t('receipt.footerHint')} error={fieldError(t, errors.footer)} {...register('footer')} />
          <div className="space-y-3 pt-1">
            <Checkbox label={t('receipt.showLogo')} description={t('receipt.showLogoHint')} {...register('showLogo')} />
            <Checkbox label={t('receipt.showTaxBreakdown')} description={t('receipt.showTaxBreakdownHint')} {...register('showTaxBreakdown')} />
            <Checkbox label={t('receipt.bilingual')} description={t('receipt.bilingualHint')} {...register('bilingual')} />
          </div>
        </div>
        <div className="flex justify-end gap-3 border-t border-line px-5 py-3">
          <Button variant="outline" disabled={!isDirty || save.isPending} onClick={() => reset(toValues(settings))}>
            {t('actions.reset', { ns: 'common' })}
          </Button>
          <Button type="submit" disabled={!isDirty || save.isPending}>
            {save.isPending && <Spinner />}
            {t('actions.save', { ns: 'common' })}
          </Button>
        </div>
      </form>

      <aside aria-label={t('receipt.preview')}>
        <p className="mb-2 text-[11px] font-medium text-muted">{t('receipt.preview')}</p>
        <ReceiptPreview settings={values} />
      </aside>
    </div>
  )
}

/** An 80 mm receipt mock-up (about 300 px wide) in the print font. */
function ReceiptPreview({ settings }: { settings: Values }) {
  const profile = useCompanyProfile()
  const tax = useTaxSettings()
  const preview = useTaxPreview(SAMPLE, true)
  const numbering = useNumberingRules()
  // The invoice number as this company's numbering would print it.
  const sampleNumber = (numbering.data?.find((r) => r.documentType === 'sales.invoice') ?? numbering.data?.[0])?.example.replace(/\d+$/, (n) => '123'.padStart(n.length, '0')) ?? 'INV-000123'
  const en = useMemo(() => i18n.getFixedT('en', 'settings'), [])
  const ar = useMemo(() => i18n.getFixedT('ar', 'settings'), [])

  if (!profile.data || !preview.data) return <Skeleton className="mx-auto h-96 w-[300px]" />
  const p = profile.data
  // Bilingual: "Total / الإجمالي"; otherwise the company's default language.
  const label = (key: string) =>
    settings.bilingual ? `${en(`receipt.labels.${key}`)} / ${ar(`receipt.labels.${key}`)}` : (p.defaultLanguage === 'ar' ? ar : en)(`receipt.labels.${key}`)

  return (
    <div
      className="mx-auto w-[300px] bg-white px-4 py-5 text-[11px] leading-snug text-black tabular-nums shadow-[0_8px_24px_rgba(20,31,51,0.12)]"
      dir={!settings.bilingual && p.defaultLanguage === 'ar' ? 'rtl' : 'ltr'}
    >
      <ReceiptHead profile={p} settings={settings} taxLabel={tax.data?.taxNumberLabel} label={label} number={sampleNumber} />
      <ReceiptBody calc={preview.data} profile={p} settings={settings} label={label} itemName={(key) => itemName(key, settings.bilingual, p.defaultLanguage)} />
      {settings.footer.trim() && <p className="mt-3 border-t border-dashed border-gray-400 pt-2 text-center whitespace-pre-line">{settings.footer.trim()}</p>}
    </div>
  )
}

function itemName(key: string, bilingual: boolean, language: string) {
  const en = i18n.getFixedT('en', 'settings')(`receipt.${key}`)
  const ar = i18n.getFixedT('ar', 'settings')(`receipt.${key}`)
  return bilingual ? `${en}\n${ar}` : language === 'ar' ? ar : en
}

function ReceiptHead({ profile, settings, taxLabel, label, number }: { profile: CompanyProfile; settings: Values; taxLabel?: string; label: (k: string) => string; number: string }) {
  return (
    <div className="text-center">
      {settings.showLogo && profile.logoUrl && <img src={profile.logoUrl} alt="" className="mx-auto mb-2 max-h-12 max-w-[140px] object-contain grayscale" />}
      <p className="text-[13px] font-bold">{profile.name}</p>
      {profile.address && <p>{profile.address}</p>}
      {profile.phone && <p dir="ltr">{profile.phone}</p>}
      {profile.taxRegistrationNo && (
        <p dir="ltr">
          {taxLabel ?? 'TRN'}: {profile.taxRegistrationNo}
        </p>
      )}
      {settings.header.trim() && <p className="mt-1 whitespace-pre-line">{settings.header.trim()}</p>}
      <p className="mt-2 border-y border-dashed border-gray-400 py-1 font-bold">{label('taxInvoice')}</p>
      <div className="mt-1 flex justify-between text-[10px]">
        <span dir="ltr">{number}</span>
        <span dir="ltr">08/12/2026 10:30</span>
      </div>
    </div>
  )
}

function ReceiptBody({
  calc,
  profile,
  settings,
  label,
  itemName,
}: {
  calc: TaxCalculation
  profile: CompanyProfile
  settings: Values
  label: (k: string) => string
  itemName: (key: string) => string
}) {
  const money = (v: number) => formatMoney(v, profile.currency, 'en')
  const r = calc.result
  const taxed = r.summary.filter((s) => s.tax > 0)
  return (
    <div className="mt-2">
      <div className="space-y-1.5 border-b border-dashed border-gray-400 pb-2">
        {r.lines.map((line) => (
          <div key={line.key}>
            <p className="whitespace-pre-line">{itemName(line.key ?? '')}</p>
            <div className="flex justify-between" dir="ltr">
              <span>
                {line.quantity} × {line.unitPrice.toFixed(2)}
              </span>
              <span>{money(line.gross)}</span>
            </div>
          </div>
        ))}
      </div>
      <dl className="mt-2 space-y-0.5">
        <Line label={label('subtotal')} value={money(r.subtotal)} />
        {settings.showTaxBreakdown && calc.taxMode !== 'None' && (
          <>
            <Line label={label(calc.pricesIncludeTax ? 'taxableIncl' : 'taxable')} value={money(r.taxableTotal)} />
            {taxed.flatMap((s) =>
              (
                [
                  ['CGST', s.cgst, s.rate / 2],
                  ['SGST', s.sgst, s.rate / 2],
                  ['IGST', s.igst, s.rate],
                  ['VAT', s.vat, s.rate],
                ] as const
              )
                .filter(([, amount]) => amount > 0)
                .map(([name, amount, rate]) => <Line key={`${s.rate}${name}`} label={`${name} ${rate}%`} value={money(amount)} />),
            )}
          </>
        )}
        <div className="mt-1 border-t border-dashed border-gray-400 pt-1 text-[13px] font-bold">
          <Line label={label('total')} value={money(r.grandTotal)} />
        </div>
      </dl>
      {calc.taxMode !== 'None' && !settings.showTaxBreakdown && calc.pricesIncludeTax && (
        <p className="mt-1 text-center text-[10px]">{label('inclusiveNote')}</p>
      )}
    </div>
  )
}

function Line({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex justify-between gap-2">
      <dt>{label}</dt>
      <dd dir="ltr" className="shrink-0">
        {value}
      </dd>
    </div>
  )
}

type TextAreaProps = React.TextareaHTMLAttributes<HTMLTextAreaElement> & { label: string; hint?: string; error?: string; ref?: React.Ref<HTMLTextAreaElement> }

function TextArea({ label, hint, error, id, ref, ...props }: TextAreaProps) {
  const fieldId = id ?? `receipt-${props.name}`
  return (
    <div>
      <label htmlFor={fieldId} className="text-[13px] font-medium text-ink">
        {label}
      </label>
      <textarea
        ref={ref}
        id={fieldId}
        rows={3}
        aria-invalid={!!error}
        aria-describedby={`${fieldId}-${error ? 'error' : 'hint'}`}
        className={`mt-1.5 w-full rounded-lg border bg-white px-3 py-2 text-[13px] text-ink focus:ring-2 focus:outline-none ${
          error ? 'border-red-400 focus:ring-red-100' : 'border-line hover:border-gray-300 focus:border-brand-500 focus:ring-brand-100'
        }`}
        {...props}
      />
      {error ? (
        <p id={`${fieldId}-error`} className="mt-1 text-xs text-red-600">
          {error}
        </p>
      ) : (
        hint && (
          <p id={`${fieldId}-hint`} className="mt-1 text-xs text-muted">
            {hint}
          </p>
        )
      )}
    </div>
  )
}
