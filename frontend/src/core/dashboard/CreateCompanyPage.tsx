import { useState, type ChangeEvent, type FormEvent, type ReactNode } from 'react'
import { ArrowLeft, Building2, CheckCircle2, ImagePlus } from 'lucide-react'
import { useNavigate } from 'react-router'
import { ApiError } from '@/shared/api/client'
import { Button } from '@/shared/ui'
import { useCreateCompanyProfile } from './hooks/useDashboard'
import type { CompanySetup } from './data/dashboardApi'

const fieldClass = 'mt-1.5 h-11 w-full rounded-lg border border-slate-200 bg-white px-3 text-sm text-slate-800 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 disabled:bg-slate-50'
const initialForm: CompanySetup = {
  name: '',
  businessType: 'Other',
  contactPerson: '',
  mobileNumber: '',
  whatsappNumber: '',
  emailAddress: '',
  website: '',
  logoUrl: '',
  countryCode: '',
  stateRegion: '',
  city: '',
  addressLine1: '',
  addressLine2: '',
  postalCode: '',
  baseCurrency: '',
  financialYearStartDate: '',
  financialYearEndDate: '',
  branchName: 'Head Office',
  branchCode: 'HO',
  taxType: 'VAT',
  taxRegistrationNumber: '',
  defaultTaxRate: null,
  taxInclusivePricing: false,
  taxExclusivePricing: true,
}

function getErrorMessage(error: unknown): string {
  if (error instanceof ApiError && error.body && typeof error.body === 'object') {
    const body = error.body as { detail?: unknown; title?: unknown; errors?: Record<string, string[]> }
    if (body.errors) return Object.values(body.errors).flat().join(' ')
    if (typeof body.detail === 'string') return body.detail
    if (typeof body.title === 'string') return body.title
    return `Company setup failed (${error.status}).`
  }
  return error instanceof Error ? error.message : 'Company setup failed. Please try again.'
}

function countryName(code: string): string {
  if (!/^[a-z]{2}$/i.test(code)) return 'Not selected'
  return new Intl.DisplayNames(['en'], { type: 'region' }).of(code.toUpperCase()) ?? code.toUpperCase()
}

function countryFlag(code: string): string {
  if (!/^[a-z]{2}$/i.test(code)) return ''
  return String.fromCodePoint(...[...code.toUpperCase()].map(char => char.charCodeAt(0) + 127397))
}

export default function CreateCompanyPage() {
  const navigate = useNavigate()
  const create = useCreateCompanyProfile()
  const [form, setForm] = useState<CompanySetup>(initialForm)
  const [logoError, setLogoError] = useState('')
  const startYear = form.financialYearStartDate.slice(0, 4)
  const endYear = form.financialYearEndDate.slice(0, 4)
  const yearName = startYear && endYear ? startYear === endYear ? startYear : `${startYear}-${endYear}` : ''

  const update = <K extends keyof CompanySetup>(key: K, value: CompanySetup[K]) => {
    setForm(current => ({ ...current, [key]: value }))
  }

  const handleLogo = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0]
    setLogoError('')
    if (!file) return
    if (!['image/png', 'image/jpeg'].includes(file.type)) {
      setLogoError('Choose a PNG or JPG image.')
      event.target.value = ''
      return
    }
    if (file.size > 256 * 1024) {
      setLogoError('Logo must be 256 KB or smaller.')
      event.target.value = ''
      return
    }
    const reader = new FileReader()
    reader.onload = () => {
      if (typeof reader.result === 'string') update('logoUrl', reader.result)
      else setLogoError('The selected logo could not be read.')
    }
    reader.onerror = () => setLogoError('The selected logo could not be read.')
    reader.readAsDataURL(file)
  }

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (form.financialYearStartDate > form.financialYearEndDate) return
    if (form.taxType !== 'NoTax' && form.defaultTaxRate === null) return
    create.mutate(form, {
      onSuccess: () => navigate('/', { replace: true }),
    })
  }

  const selectTaxType = (value: CompanySetup['taxType']) => {
    setForm(current => ({
      ...current,
      taxType: value,
      taxRegistrationNumber: value === 'NoTax' ? '' : current.taxRegistrationNumber,
      defaultTaxRate: value === 'NoTax' ? null : current.defaultTaxRate,
    }))
  }

  const back = () => {
    if (window.history.state?.idx) navigate(-1)
    else navigate('/')
  }

  return <main className="min-h-full bg-[#f8fafc] px-4 py-6 sm:px-6 lg:px-8">
    <div className="mx-auto max-w-[1440px]">
      <header className="mb-6 flex flex-wrap items-center justify-between gap-4">
        <div className="flex items-start gap-3">
          <span className="mt-1 grid size-11 shrink-0 place-items-center rounded-xl bg-indigo-50 text-indigo-600"><Building2 size={22} /></span>
          <div>
            <h1 className="text-2xl font-bold tracking-tight text-slate-900">Create Company</h1>
            <p className="mt-1 max-w-2xl text-sm text-slate-500">Add a new company and configure its basic details, financial period and tax settings.</p>
          </div>
        </div>
        <Button variant="outline" onClick={back}><ArrowLeft size={15} /> Back</Button>
      </header>

      <div className="grid items-start gap-5 xl:grid-cols-[minmax(0,1fr)_300px]">
        <form onSubmit={submit} className="min-w-0 overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          {create.isError && <p role="alert" className="m-5 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">{getErrorMessage(create.error)}</p>}
          {form.financialYearStartDate && form.financialYearEndDate && form.financialYearStartDate > form.financialYearEndDate
            && <p role="alert" className="m-5 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">End date must be on or after the start date.</p>}

          <div className="divide-y divide-slate-200">
            <FormSection number="01" title="Company Information" description="Provide the company identity and primary contact details.">
              <div className="grid gap-4 md:grid-cols-2">
                <Field label="Company Name" required><input required maxLength={200} autoComplete="organization" value={form.name} onChange={event => update('name', event.target.value)} className={fieldClass} placeholder="Company legal name" /></Field>
                <Field label="Business Type"><select value={form.businessType} onChange={event => update('businessType', event.target.value as CompanySetup['businessType'])} className={fieldClass}>
                  <option value="Retail">Retail</option><option value="RetailAndDistribution">Retail and Distribution</option><option value="Restaurant">Restaurant</option><option value="Laundry">Laundry</option><option value="Gym">Gym</option><option value="Other">Other</option>
                </select></Field>
                <Field label="Contact Person"><input maxLength={200} autoComplete="name" value={form.contactPerson} onChange={event => update('contactPerson', event.target.value)} className={fieldClass} /></Field>
                <Field label="Mobile Number" required><input required maxLength={32} type="tel" autoComplete="tel" value={form.mobileNumber} onChange={event => update('mobileNumber', event.target.value)} className={fieldClass} /></Field>
                <Field label="WhatsApp Number"><input maxLength={32} type="tel" value={form.whatsappNumber} onChange={event => update('whatsappNumber', event.target.value)} className={fieldClass} /></Field>
                <Field label="Email Address" required><input required maxLength={320} type="email" autoComplete="email" value={form.emailAddress} onChange={event => update('emailAddress', event.target.value)} className={fieldClass} /></Field>
                <Field label="Website"><input maxLength={2048} type="url" value={form.website} onChange={event => update('website', event.target.value)} className={fieldClass} placeholder="https://" /></Field>
                <Field label="Company Logo" hint="PNG or JPG, up to 256 KB.">
                  <div className="mt-1.5 flex h-11 items-center gap-3">
                    <label className="inline-flex h-10 cursor-pointer items-center gap-2 rounded-lg border border-slate-200 px-3 text-sm text-slate-700 hover:bg-slate-50">
                      <ImagePlus size={16} /> Choose image
                      <input type="file" accept="image/png,image/jpeg" onChange={handleLogo} className="sr-only" />
                    </label>
                    {form.logoUrl && <img src={form.logoUrl} alt="Company logo preview" className="size-10 rounded-lg border border-slate-200 object-contain" />}
                  </div>
                  {logoError && <span role="alert" className="mt-1 block text-xs text-red-600">{logoError}</span>}
                </Field>
              </div>
            </FormSection>

            <FormSection number="02" title="Address Information" description="Country uses an ISO 3166-1 alpha-2 code because no country master is configured yet.">
              <div className="grid gap-4 md:grid-cols-2">
                <Field label="Country Code" required hint="Two-letter ISO code, such as BH or IN.">
                  <div className="relative">
                    {countryFlag(form.countryCode) && <span aria-hidden="true" className="absolute start-3 top-1/2 -translate-y-1/2 text-lg">{countryFlag(form.countryCode)}</span>}
                    <input required minLength={2} maxLength={2} pattern="[A-Za-z]{2}" autoComplete="country" value={form.countryCode} onChange={event => update('countryCode', event.target.value.toUpperCase())} className={`${fieldClass} ${countryFlag(form.countryCode) ? 'ps-10' : ''}`} placeholder="BH" />
                  </div>
                </Field>
                <Field label="State / Region"><input maxLength={100} autoComplete="address-level1" value={form.stateRegion} onChange={event => update('stateRegion', event.target.value)} className={fieldClass} /></Field>
                <Field label="City"><input maxLength={100} autoComplete="address-level2" value={form.city} onChange={event => update('city', event.target.value)} className={fieldClass} /></Field>
                <Field label="Postal Code"><input maxLength={32} autoComplete="postal-code" value={form.postalCode} onChange={event => update('postalCode', event.target.value)} className={fieldClass} /></Field>
                <Field label="Address Line 1"><input maxLength={200} autoComplete="address-line1" value={form.addressLine1} onChange={event => update('addressLine1', event.target.value)} className={fieldClass} /></Field>
                <Field label="Address Line 2"><input maxLength={200} autoComplete="address-line2" value={form.addressLine2} onChange={event => update('addressLine2', event.target.value)} className={fieldClass} /></Field>
              </div>
            </FormSection>

            <FormSection number="03" title="Financial Period" description="The chosen dates create the company's default fiscal year and voucher series.">
              <div className="grid gap-4 md:grid-cols-2">
                <Field label="Fiscal Year" required hint="Generated from the selected date range.">
                  <input required readOnly value={yearName} className={`${fieldClass} bg-slate-50`} placeholder="Choose start and end dates" />
                </Field>
                <Field label="Base Currency" required hint="Three-letter ISO 4217 currency code.">
                  <input required minLength={3} maxLength={3} pattern="[A-Za-z]{3}" value={form.baseCurrency} onChange={event => update('baseCurrency', event.target.value.toUpperCase())} className={fieldClass} placeholder="BHD" />
                </Field>
                <Field label="Start Date" required><input required type="date" value={form.financialYearStartDate} onChange={event => update('financialYearStartDate', event.target.value)} className={fieldClass} /></Field>
                <Field label="End Date" required><input required type="date" min={form.financialYearStartDate || undefined} value={form.financialYearEndDate} onChange={event => update('financialYearEndDate', event.target.value)} className={fieldClass} /></Field>
                <Field label="Initial Branch Name" required><input required maxLength={200} value={form.branchName} onChange={event => update('branchName', event.target.value)} className={fieldClass} /></Field>
                <Field label="Branch Code" required><input required maxLength={32} value={form.branchCode} onChange={event => update('branchCode', event.target.value.toUpperCase())} className={fieldClass} /></Field>
              </div>
            </FormSection>

            <FormSection number="04" title="Tax Information" description="No Tax disables registration and default rate fields. Rates are entered here because no Tax Master exists yet.">
              <div className="grid gap-4 md:grid-cols-2">
                <Field label="Tax Type" required><select required value={form.taxType} onChange={event => selectTaxType(event.target.value as CompanySetup['taxType'])} className={fieldClass}>
                  <option value="VAT">VAT</option><option value="GST">GST</option><option value="SalesTax">Sales Tax</option><option value="NoTax">No Tax</option>
                </select></Field>
                <Field label="Tax Registration Number"><input disabled={form.taxType === 'NoTax'} maxLength={64} value={form.taxRegistrationNumber} onChange={event => update('taxRegistrationNumber', event.target.value)} className={fieldClass} /></Field>
                <Field label="Default Tax Rate %" required={form.taxType !== 'NoTax'}><input disabled={form.taxType === 'NoTax'} required={form.taxType !== 'NoTax'} min="0" step="0.0001" type="number" value={form.defaultTaxRate ?? ''} onChange={event => update('defaultTaxRate', event.target.value === '' ? null : Number(event.target.value))} className={fieldClass} placeholder="Set by your tax configuration" /></Field>
                <fieldset className="min-w-0">
                  <legend className="text-sm font-medium text-slate-700">Pricing Mode <span className="text-red-500">*</span></legend>
                  <div className="mt-1.5 grid h-11 grid-cols-2 rounded-lg border border-slate-200 p-1">
                    <label className={`flex cursor-pointer items-center justify-center gap-2 rounded-md text-sm ${form.taxInclusivePricing ? 'bg-indigo-50 font-medium text-indigo-700' : 'text-slate-600'}`}><input type="radio" name="pricing" checked={form.taxInclusivePricing} onChange={() => setForm(current => ({ ...current, taxInclusivePricing: true, taxExclusivePricing: false }))} className="accent-indigo-600" />Inclusive</label>
                    <label className={`flex cursor-pointer items-center justify-center gap-2 rounded-md text-sm ${form.taxExclusivePricing ? 'bg-indigo-50 font-medium text-indigo-700' : 'text-slate-600'}`}><input type="radio" name="pricing" checked={form.taxExclusivePricing} onChange={() => setForm(current => ({ ...current, taxInclusivePricing: false, taxExclusivePricing: true }))} className="accent-indigo-600" />Exclusive</label>
                  </div>
                </fieldset>
              </div>
            </FormSection>
          </div>

          <footer className="flex flex-wrap justify-end gap-2 border-t border-slate-200 bg-slate-50/70 px-5 py-4">
            <Button type="button" variant="outline" onClick={back} disabled={create.isPending}>Cancel</Button>
            <Button type="submit" variant="outline" disabled={create.isPending}>
              {create.isPending ? 'Saving…' : 'Save & Continue'}
            </Button>
            <Button type="submit" disabled={create.isPending}>{create.isPending ? 'Saving…' : 'Save Company'}</Button>
          </footer>
        </form>

        <aside className="space-y-4 xl:sticky xl:top-5">
          <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
            <div className="border-b border-slate-100 px-5 py-4">
              <h2 className="text-base font-semibold text-slate-900">Company Setup Summary</h2>
              <p className="mt-1 text-xs text-slate-500">Updates as you complete the form.</p>
            </div>
            <dl className="divide-y divide-slate-100 px-5">
              <SummaryItem label="Company" value={form.name.trim() || ''} />
              <SummaryItem label="Fiscal Year" value={yearName} />
              <SummaryItem label="Base Currency" value={form.baseCurrency.toUpperCase()} />
              <SummaryItem label="Country" value={countryName(form.countryCode)} />
              <SummaryItem label="Tax Type" value={form.taxType === 'NoTax' ? 'No Tax' : form.taxType === 'SalesTax' ? 'Sales Tax' : form.taxType} />
              <SummaryItem label="Tax Rate" value={form.taxType === 'NoTax' ? 'Not applicable' : form.defaultTaxRate === null ? '' : `${form.defaultTaxRate}%`} />
              <SummaryItem label="Company Status" value="" complete />
            </dl>
            <div className="m-4 flex items-center gap-2 rounded-lg bg-emerald-50 px-3 py-2.5 text-xs font-medium text-emerald-700"><CheckCircle2 size={15} /> Company starts as Active</div>
          </section>
          <section className="rounded-xl border border-indigo-100 bg-indigo-50/70 p-4 text-xs leading-5 text-indigo-900">
            Saving also creates the Head Office branch, the default fiscal year, owner access, and default voucher series.
          </section>
        </aside>
      </div>
    </div>
  </main>
}

function FormSection({ number, title, description, children }: { number: string; title: string; description: string; children: ReactNode }) {
  return <details open className="group">
    <summary className="cursor-pointer list-none px-5 py-4 marker:hidden [&::-webkit-details-marker]:hidden">
      <span className="flex items-center gap-3">
        <span className="grid size-8 shrink-0 place-items-center rounded-lg bg-indigo-50 text-xs font-semibold text-indigo-700">{number}</span>
        <span><span className="block text-sm font-semibold text-slate-900">{title}</span><span className="mt-0.5 block text-xs text-slate-500">{description}</span></span>
      </span>
    </summary>
    <div className="px-5 pb-5 ps-16">{children}</div>
  </details>
}

function Field({ label, required, hint, children }: { label: string; required?: boolean; hint?: string; children: ReactNode }) {
  return <label className="block min-w-0 text-sm font-medium text-slate-700">
    {label}{required && <span className="ms-1 text-red-500">*</span>}
    {children}
    {hint && <span className="mt-1 block text-[11px] font-normal text-slate-500">{hint}</span>}
  </label>
}

function SummaryItem({ label, value, complete = false }: { label: string; value: string; complete?: boolean }) {
  return <div className="flex items-center justify-between gap-3 py-3">
    <dt className="text-xs text-slate-500">{label}</dt>
    <dd className={`truncate text-right text-xs font-medium ${value ? 'text-slate-800' : 'text-slate-400'}`}>{complete ? <span className="rounded-full bg-emerald-100 px-2 py-0.5 text-[10px] text-emerald-700">Active</span> : value || 'Incomplete'}</dd>
  </div>
}
