// Money helpers: amounts are handled in minor units (cents) to avoid floating-point drift.
export const toMinor = (amount: number): number => Math.round(amount * 100)

export const fromMinor = (minor: number): number => minor / 100

export function formatMoney(amount: number, currency = 'USD', locale?: string): string {
  return new Intl.NumberFormat(locale, { style: 'currency', currency }).format(amount)
}
