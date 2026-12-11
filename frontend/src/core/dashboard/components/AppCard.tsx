// One enabled application tile: tinted icon, name + description, Active badge and "Open application".
import { motion, useReducedMotion } from 'framer-motion'
import { ArrowRight } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { StatusBadge } from '@/shared/ui'
import type { AppModule } from '../data/types'
import { appIcons, appTints } from './appVisuals'
import { useFadeUp } from './motion'

type Props = { app: AppModule; index: number }

export function AppCard({ app, index }: Props) {
  const { t } = useTranslation()
  const fadeUp = useFadeUp()
  const reduceMotion = useReducedMotion()
  const Icon = appIcons[app.icon]
  const name = t(`apps.${app.key}.name`)

  return (
    <motion.article
      {...fadeUp(index + 2)}
      whileHover={reduceMotion ? undefined : { y: -2 }}
      className="flex min-h-32 flex-col rounded-xl border border-line bg-white p-[18px] transition-colors hover:border-gray-300"
    >
      <div className="flex items-start gap-3">
        <span aria-hidden="true" className={`flex size-9 shrink-0 items-center justify-center rounded-lg ${appTints[app.tint]}`}>
          <Icon size={18} strokeWidth={1.75} />
        </span>
        <div className="min-w-0">
          <h3 className="text-sm leading-5 font-semibold text-ink">{name}</h3>
          <p className="mt-0.5 line-clamp-2 text-[11px] text-muted">{t(`apps.${app.key}.description`)}</p>
        </div>
      </div>

      <div className="mt-auto flex items-center justify-between gap-3 pt-3">
        <StatusBadge tone="success" label={t(`status.${app.status}`)} />
        <Link
          to={app.key === 'supermarket' ? '/supermarket' : `/apps/${app.key}`}
          aria-label={`${t('apps.open')}: ${name}`}
          className="focus-ring inline-flex items-center gap-1 rounded-md text-xs font-medium text-brand-600 hover:text-brand-700"
        >
          {t('apps.open')}
          <ArrowRight size={16} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
        </Link>
      </div>
    </motion.article>
  )
}
