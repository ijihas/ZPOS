// Placeholder for screens built in a later phase: translated title and a short note.
import { Construction } from 'lucide-react'
import { useTranslation } from 'react-i18next'

/** titleKey is a key in the "common" namespace (placeholders.*). */
export function PagePlaceholder({ titleKey }: { titleKey: string }) {
  const { t } = useTranslation('common')
  return (
    <div className="flex flex-col items-center rounded-xl border border-dashed border-line bg-white px-6 py-12 text-center">
      <span aria-hidden="true" className="flex size-10 items-center justify-center rounded-[10px] bg-gray-100 text-muted">
        <Construction size={18} strokeWidth={1.75} />
      </span>
      <h1 className="mt-3 text-[15px] font-semibold text-ink">{t(titleKey)}</h1>
      <p className="mt-1 max-w-sm text-xs text-muted">{t('placeholders.note')}</p>
    </div>
  )
}
