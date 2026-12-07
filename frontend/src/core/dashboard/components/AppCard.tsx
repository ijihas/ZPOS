// One application tile: tinted icon, name + description, status badge and the action for that status
// (Active → open, Not enabled → enable when allowed, Coming soon → none).
import { motion, useReducedMotion } from 'framer-motion'
import { ArrowRight } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { Button, StatusBadge } from '@/shared/ui'
import type { AppModule } from '../data/types'
import { appPath, appVisual } from './appVisuals'
import { useFadeUp } from './motion'

type Props = {
  app: AppModule
  index: number
  /** Shown when the user may enable apps; undefined hides the Enable button. */
  onEnable?: (app: AppModule) => void
  enabling?: boolean
}

export function AppCard({ app, index, onEnable, enabling }: Props) {
  const { t } = useTranslation()
  const fadeUp = useFadeUp()
  const reduceMotion = useReducedMotion()
  const { Icon, tint } = appVisual(app.key)
  const name = t(`apps.${app.key}.name`)
  const active = app.status === 'Active'

  return (
    <motion.article
      {...fadeUp(index + 2)}
      whileHover={reduceMotion || !active ? undefined : { y: -2 }}
      className={`flex min-h-32 flex-col rounded-xl border border-line bg-white p-[18px] transition-colors ${active ? 'hover:border-gray-300' : ''}`}
    >
      <div className="flex items-start gap-3">
        <span aria-hidden="true" className={`flex size-9 shrink-0 items-center justify-center rounded-lg ${tint} ${active ? '' : 'opacity-60'}`}>
          <Icon size={18} strokeWidth={1.75} />
        </span>
        <div className="min-w-0">
          <h3 className={`text-[15px] leading-5 font-semibold ${active ? 'text-ink' : 'text-ink/70'}`}>{name}</h3>
          <p className="mt-0.5 line-clamp-2 text-xs text-muted">{t(`apps.${app.key}.description`)}</p>
        </div>
      </div>

      <div className="mt-auto flex items-center justify-between gap-3 pt-3">
        {app.isComingSoon ? (
          <StatusBadge tone="info" label={t('status.ComingSoon')} />
        ) : (
          <StatusBadge tone={active ? 'success' : 'neutral'} label={t(`status.${app.status}`)} />
        )}

        {active && (
          <Link
            to={appPath(app.key)}
            aria-label={`${t('apps.open')}: ${name}`}
            className="focus-ring inline-flex items-center gap-1 rounded-md text-[13px] font-medium text-brand-600 hover:text-brand-700"
          >
            {t('apps.open')}
            <ArrowRight size={16} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
          </Link>
        )}
        {!active && !app.isComingSoon && onEnable && app.includedInPlan && (
          <Button size="sm" variant="outline" disabled={enabling} onClick={() => onEnable(app)} aria-label={`${t('apps.enable')}: ${name}`}>
            {t('apps.enable')}
          </Button>
        )}
        {!active && !app.isComingSoon && !app.includedInPlan && <span className="text-xs text-muted">{t('apps.notInPlan')}</span>}
      </div>
    </motion.article>
  )
}
