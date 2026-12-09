// Formatting for the inventory screens: money/quantity in the company's currency, table cell classes, date helpers.
import { useTranslation } from 'react-i18next'
import { useCurrentCompany } from '@/core/dashboard/hooks/useDashboard'
import { localeFor } from '@/shared/utils/format'

/** Formatters for the selected company: money (2 decimals), costs (up to 4), quantities (up to 4, no padding). */
export function useFormat() {
  const { i18n } = useTranslation()
  const company = useCurrentCompany()
  const currency = company.data?.currency ?? 'INR'
  const locale = localeFor(i18n.resolvedLanguage)
  const money = new Intl.NumberFormat(locale, { style: 'currency', currency, minimumFractionDigits: 2, maximumFractionDigits: 2 })
  const cost = new Intl.NumberFormat(locale, { minimumFractionDigits: 2, maximumFractionDigits: 4 })
  const qty = new Intl.NumberFormat(locale, { maximumFractionDigits: 4 })
  const date = new Intl.DateTimeFormat(locale, { day: '2-digit', month: 'short', year: 'numeric', timeZone: 'UTC' })
  return {
    currency,
    money: (v: number) => money.format(v),
    cost: (v: number) => cost.format(v),
    qty: (v: number) => qty.format(v),
    date: (v: string) => date.format(new Date(v)),
  }
}

export const thClass = 'px-3 py-2.5 text-start text-[11px] font-medium whitespace-nowrap text-muted'
export const tdClass = 'px-3 py-2.5 align-middle'

/** "2026-12-09" for date inputs (today, local time). */
export const today = () => {
  const d = new Date()
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`
}

/** The date part of an API date ("2026-12-09T00:00:00Z" → "2026-12-09"). */
export const dateInput = (value: string | null | undefined) => (value ? value.slice(0, 10) : '')

