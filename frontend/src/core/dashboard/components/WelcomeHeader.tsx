// Greeting, subtitle and today's date (e.g. "4 December 2026"), localised and in the company's timezone.
import { motion } from 'framer-motion'
import { Calendar } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { formatDate } from '@/shared/utils/format'
import { useFadeUp } from './motion'

export function WelcomeHeader({ name, timeZone }: { name?: string; timeZone?: string }) {
  const { t, i18n } = useTranslation()
  const fadeUp = useFadeUp()
  const [now] = useState(() => new Date())

  return (
    <motion.div {...fadeUp(0)} className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
      <div>
        <h1 className="text-[22px] leading-7 font-bold tracking-tight text-ink sm:text-[26px] sm:leading-8">
          {name ? t('welcome.title', { name }) : t('welcome.titleAnonymous')}
        </h1>
        <p className="mt-1 text-[13px] text-muted sm:text-sm">{t('welcome.subtitle')}</p>
      </div>
      <p className="flex items-center gap-1.5 text-xs text-muted">
        <Calendar size={14} strokeWidth={1.75} aria-hidden="true" />
        <span className="sr-only">{t('welcome.today')}: </span>
        <time dateTime={now.toISOString().slice(0, 10)}>{formatDate(now, i18n.resolvedLanguage, timeZone)}</time>
      </p>
    </motion.div>
  )
}
