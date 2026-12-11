// Greeting, subtitle and today's date (e.g. "4 December 2026"), localised.
import { motion } from 'framer-motion'
import { Calendar } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useFadeUp } from './motion'

export function WelcomeHeader({ name }: { name: string }) {
  const { t, i18n } = useTranslation()
  const fadeUp = useFadeUp()
  const [now] = useState(() => new Date())
  const locale = i18n.resolvedLanguage === 'ar' ? 'ar-u-nu-latn' : 'en-GB'
  const today = new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'long', year: 'numeric' }).format(now)

  return (
    <motion.div {...fadeUp(0)} className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
      <div>
        <h1 className="text-[20px] leading-6 font-bold tracking-tight text-ink sm:text-[23px] sm:leading-7">{t('welcome.title', { name })}</h1>
        <p className="mt-1 text-xs text-muted sm:text-[13px]">{t('welcome.subtitle')}</p>
      </div>
      <p className="flex items-center gap-1.5 text-xs text-muted">
        <Calendar size={14} strokeWidth={1.75} aria-hidden="true" />
        <span className="sr-only">{t('welcome.today')}: </span>
        <time dateTime={now.toISOString().slice(0, 10)}>{today}</time>
      </p>
    </motion.div>
  )
}
