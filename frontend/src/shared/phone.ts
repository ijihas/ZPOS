// Phone numbers for the supported countries (spec 4.1): dial codes, flags, length rules and a default guessed from the
// browser. Mirrors backend Countries/PhoneNumbers, which re-validate every number.
import ae from '@/assets/flags/ae.svg'
import bh from '@/assets/flags/bh.svg'
import flagIn from '@/assets/flags/in.svg'
import kw from '@/assets/flags/kw.svg'
import om from '@/assets/flags/om.svg'
import qa from '@/assets/flags/qa.svg'
import sa from '@/assets/flags/sa.svg'

export type PhoneCountry = { code: string; dialCode: string; flag: string; digits: number[]; timezone: string }

export const PHONE_COUNTRIES: PhoneCountry[] = [
  { code: 'IN', dialCode: '+91', flag: flagIn, digits: [10], timezone: 'Asia/Kolkata' },
  { code: 'AE', dialCode: '+971', flag: ae, digits: [8, 9], timezone: 'Asia/Dubai' },
  { code: 'SA', dialCode: '+966', flag: sa, digits: [8, 9], timezone: 'Asia/Riyadh' },
  { code: 'QA', dialCode: '+974', flag: qa, digits: [8], timezone: 'Asia/Qatar' },
  { code: 'OM', dialCode: '+968', flag: om, digits: [8], timezone: 'Asia/Muscat' },
  { code: 'KW', dialCode: '+965', flag: kw, digits: [8], timezone: 'Asia/Kuwait' },
  { code: 'BH', dialCode: '+973', flag: bh, digits: [8], timezone: 'Asia/Bahrain' },
]

export const phoneCountry = (dialCode: string) => PHONE_COUNTRIES.find((c) => c.dialCode === dialCode) ?? PHONE_COUNTRIES[0]

/** National digits (separators and one leading trunk 0 removed), or null when not a valid number for the country. */
export function normalizePhone(dialCode: string, raw: string): string | null {
  const value = raw.trim()
  if (!value || /[^\d\s\-.()]/.test(value)) return null
  let digits = value.replace(/\D/g, '')
  if (digits.startsWith('0')) digits = digits.slice(1)
  const country = phoneCountry(dialCode)
  if (!country.digits.includes(digits.length)) return null
  if (country.code === 'IN' && !/^[6-9]/.test(digits)) return null
  return digits
}

/** The browser's country when it is a supported one (time zone first, then the locale's region), else India. */
export function guessDialCode(): string {
  const zone = Intl.DateTimeFormat().resolvedOptions().timeZone
  const byZone = PHONE_COUNTRIES.find((c) => c.timezone === zone)
  if (byZone) return byZone.dialCode
  const region = navigator.languages.map((l) => l.split('-')[1]?.toUpperCase()).find((r) => r && PHONE_COUNTRIES.some((c) => c.code === r))
  return PHONE_COUNTRIES.find((c) => c.code === region)?.dialCode ?? PHONE_COUNTRIES[0].dialCode
}
