// Tax settings (spec 5.2): registered or not (the country's regime or no tax), prices entered inclusive or exclusive of
// tax, and the default rate (a GST slab in India, the VAT rate or 0 in the GCC). A worked example is calculated by the
// server with the unsaved choices' effect explained.
import { Info } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useCompanyProfile, useTaxPreview, useTaxSettings, useUpdateTaxSettings, type TaxSettings } from '@/core/settings/companySettingsApi'
import type { TaxMode } from '@/core/dashboard/data/types'
import { errorMessage } from '@/shared/forms'
import { Button, FormError, PageHeader, SelectField, Skeleton, Spinner, useToast } from '@/shared/ui'
import { formatMoney } from '@/shared/utils/format'

export default function TaxSettingsPage() {
  const { t } = useTranslation('settings')
  const tax = useTaxSettings()

  return (
    <section>
      <PageHeader title={t('tax.title')} description={t('tax.description')} />
      {tax.isPending ? (
        <Skeleton className="h-64 w-full rounded-xl" />
      ) : tax.isError ? (
        <FormError message={errorMessage(t, tax.error)} />
      ) : (
        <TaxForm key={JSON.stringify(tax.data)} settings={tax.data} />
      )}
    </section>
  )
}

function TaxForm({ settings }: { settings: TaxSettings }) {
  const { t, i18n } = useTranslation('settings')
  const toast = useToast()
  const save = useUpdateTaxSettings()
  const profile = useCompanyProfile()
  const [mode, setMode] = useState<TaxMode>(settings.taxMode)
  const [inclusive, setInclusive] = useState(settings.pricesIncludeTax)
  const [rate, setRate] = useState(settings.defaultTaxRate)

  const registered = mode !== 'None'
  const rates = settings.allowedRates
  const dirty = mode !== settings.taxMode || (registered && (inclusive !== settings.pricesIncludeTax || rate !== settings.defaultTaxRate))
  const currency = profile.data?.currency ?? 'INR'
  const preview = useTaxPreview([{ quantity: 1, unitPrice: 100 }], !dirty)

  const submit = () =>
    save.mutate(
      { taxMode: mode, pricesIncludeTax: inclusive, defaultTaxRate: registered ? rate : 0 },
      { onSuccess: () => toast.success(t('tax.saved')), onError: (error) => toast.error(errorMessage(t, error)) },
    )

  const money = (v: number) => formatMoney(v, currency, i18n.resolvedLanguage)
  const result = preview.data?.result

  return (
    <div className="grid grid-cols-1 gap-5 lg:grid-cols-[1fr_320px]">
      <div className="rounded-xl border border-line bg-white">
        <div className="space-y-6 p-5">
          <fieldset>
            <legend className="text-[13px] font-semibold text-ink">{t('tax.registration')}</legend>
            <div className="mt-3 grid grid-cols-1 gap-3 sm:grid-cols-2">
              <Choice
                name="taxMode"
                checked={mode === settings.registeredTaxMode}
                onChange={() => {
                  setMode(settings.registeredTaxMode)
                  // Coming from "no tax" (rate 0): start from the usual rate (18 % GST, or the country's VAT).
                  if (rate === 0) setRate(rates.includes(18) ? 18 : (rates.at(-1) ?? 0))
                }}
                title={t(`taxModes.${settings.registeredTaxMode}`)}
                body={t(settings.registeredTaxMode === 'IndiaGST' ? 'tax.gstBody' : 'tax.vatBody')}
              />
              <Choice name="taxMode" checked={mode === 'None'} onChange={() => setMode('None')} title={t('taxModes.None')} body={t('tax.noneBody')} />
            </div>
          </fieldset>

          {registered && (
            <>
              <fieldset>
                <legend className="text-[13px] font-semibold text-ink">{t('tax.priceEntry')}</legend>
                <div className="mt-3 grid grid-cols-1 gap-3 sm:grid-cols-2">
                  <Choice name="pricing" checked={inclusive} onChange={() => setInclusive(true)} title={t('tax.inclusive')} body={t('tax.inclusiveBody')} />
                  <Choice name="pricing" checked={!inclusive} onChange={() => setInclusive(false)} title={t('tax.exclusive')} body={t('tax.exclusiveBody')} />
                </div>
              </fieldset>

              <div className="max-w-xs">
                <SelectField label={t('tax.defaultRate')} hint={t('tax.defaultRateHint')} value={String(rate)} onChange={(e) => setRate(Number(e.target.value))}>
                  {rates.map((r) => (
                    <option key={r} value={r}>
                      {r} %
                    </option>
                  ))}
                </SelectField>
              </div>

              <p className="flex gap-2 rounded-lg bg-brand-50 px-3 py-2.5 text-xs text-brand-800">
                <Info size={14} strokeWidth={2} aria-hidden="true" className="mt-px shrink-0" />
                <span>
                  {settings.taxRegistrationNo
                    ? t('tax.registeredAs', { label: settings.taxNumberLabel, number: settings.taxRegistrationNo })
                    : t('tax.noNumber', { label: settings.taxNumberLabel })}{' '}
                  {settings.registeredTaxMode === 'IndiaGST' && (settings.stateCode ? t('tax.stateNote', { state: settings.stateCode }) : t('tax.noState'))}{' '}
                  <Link to="/settings/company" className="focus-ring rounded font-medium underline">
                    {t('tax.editProfile')}
                  </Link>
                </span>
              </p>
            </>
          )}
        </div>
        <div className="flex justify-end gap-3 border-t border-line px-5 py-3">
          <Button type="button" disabled={!dirty || save.isPending} onClick={submit}>
            {save.isPending && <Spinner />}
            {t('actions.save', { ns: 'common' })}
          </Button>
        </div>
      </div>

      <aside aria-labelledby="tax-example" className="h-fit rounded-xl border border-line bg-white p-5">
        <h2 id="tax-example" className="text-[13px] font-semibold text-ink">
          {t('tax.exampleTitle')}
        </h2>
        <p className="mt-0.5 text-xs text-muted">{dirty ? t('tax.exampleUnsaved') : t('tax.exampleBody', { price: money(100) })}</p>
        {!dirty && result && (
          <dl className="mt-4 space-y-1.5 text-[13px]">
            <Row label={t('tax.taxable')} value={money(result.taxableTotal)} />
            {result.summary
              .filter((s) => s.tax > 0)
              .flatMap((s) =>
                (
                  [
                    ['CGST', s.cgst, s.rate / 2],
                    ['SGST', s.sgst, s.rate / 2],
                    ['IGST', s.igst, s.rate],
                    ['VAT', s.vat, s.rate],
                  ] as const
                )
                  .filter(([, amount]) => amount > 0)
                  .map(([name, amount, r]) => <Row key={`${s.rate}-${name}`} label={`${name} ${r} %`} value={money(amount)} />),
              )}
            <div className="border-t border-line pt-1.5">
              <Row label={t('tax.total')} value={money(result.grandTotal)} strong />
            </div>
          </dl>
        )}
      </aside>
    </div>
  )
}

function Choice({ name, checked, onChange, title, body }: { name: string; checked: boolean; onChange: () => void; title: string; body: string }) {
  return (
    <label
      className={`flex cursor-pointer gap-3 rounded-lg border p-3 transition-colors has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-brand-100 ${
        checked ? 'border-brand-500 bg-brand-50/40' : 'border-line hover:border-gray-300'
      }`}
    >
      <input type="radio" name={name} checked={checked} onChange={onChange} className="mt-0.5 size-4 shrink-0 accent-brand-600" />
      <span>
        <span className="block text-[13px] font-medium text-ink">{title}</span>
        <span className="mt-0.5 block text-xs text-muted">{body}</span>
      </span>
    </label>
  )
}

function Row({ label, value, strong }: { label: string; value: string; strong?: boolean }) {
  return (
    <div className={`flex justify-between gap-3 ${strong ? 'font-semibold text-ink' : 'text-muted'}`}>
      <dt>{label}</dt>
      <dd dir="ltr" className="tabular-nums">
        {value}
      </dd>
    </div>
  )
}
