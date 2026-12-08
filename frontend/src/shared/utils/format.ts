// Dates and numbers via Intl in the UI language; dates in the company's timezone when one is known (spec 5.13).
// Arabic uses Latin digits ("ar-u-nu-latn"), which is what GCC POS users expect on receipts and screens.
export const localeFor = (language: string | undefined) => (language === 'ar' ? 'ar-u-nu-latn' : 'en-GB')

export function formatDate(value: Date | string, language: string | undefined, timeZone?: string): string {
  const date = typeof value === 'string' ? new Date(value) : value
  return new Intl.DateTimeFormat(localeFor(language), { day: 'numeric', month: 'long', year: 'numeric', timeZone }).format(date)
}

export function formatNumber(value: number, language: string | undefined): string {
  return new Intl.NumberFormat(localeFor(language)).format(value)
}

/** Money in the company's currency with 2 decimals, e.g. "₹1,180.00" / "AED 105.00" (Latin digits in Arabic too). */
export function formatMoney(value: number, currency: string, language: string | undefined): string {
  try {
    return new Intl.NumberFormat(localeFor(language), { style: 'currency', currency, minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(value)
  } catch {
    return `${currency} ${value.toFixed(2)}`
  }
}
