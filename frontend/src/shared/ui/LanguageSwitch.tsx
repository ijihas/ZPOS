// "English / العربية" toggle; the active language is darker. Changing it flips <html dir> via i18n.ts.
import { useTranslation } from 'react-i18next'

const options = [
  { code: 'en', label: 'English' },
  { code: 'ar', label: 'العربية' },
] as const

export function LanguageSwitch({ compact = false }: { compact?: boolean }) {
  const { t, i18n } = useTranslation()
  const current = i18n.resolvedLanguage

  // Small screens: one button that switches to the other language.
  if (compact) {
    const other = options.find((o) => o.code !== current) ?? options[0]
    return (
      <button
        type="button"
        lang={other.code}
        aria-label={`${t('topBar.language')}: ${other.label}`}
        onClick={() => void i18n.changeLanguage(other.code)}
        className="focus-ring rounded-lg px-2 py-1.5 text-[13px] font-medium text-muted hover:bg-gray-100 hover:text-ink"
      >
        {other.code === 'ar' ? 'ع' : 'EN'}
      </button>
    )
  }

  return (
    <div role="group" aria-label={t('topBar.language')} className="flex items-center text-[13px]">
      {options.map((option, i) => (
        <span key={option.code} className="flex items-center">
          {i > 0 && <span aria-hidden="true" className="px-1 text-gray-300">/</span>}
          <button
            type="button"
            lang={option.code}
            aria-pressed={current === option.code}
            onClick={() => void i18n.changeLanguage(option.code)}
            className={`focus-ring rounded-md px-1 py-0.5 transition-colors ${
              current === option.code ? 'font-medium text-ink' : 'text-muted hover:text-ink'
            }`}
          >
            {option.label}
          </button>
        </span>
      ))}
    </div>
  )
}
