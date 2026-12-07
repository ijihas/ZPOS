// One application tile (Figma launcher): tinted icon, name + description, a status pill and the action for that state.
//   Inventory & Accounts → "Active · Included" + Open        Active → "Active" + Open
//   Not enabled          → "Set up" (confirm) when allowed    Coming soon → no action
//   No company yet       → dimmed, "Create a company first"
import { motion, useReducedMotion } from 'framer-motion'
import { ArrowRight } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import type { AppModule } from '../data/types'
import { appPath, appVisual } from './appVisuals'
import { useFadeUp } from './motion'

type Props = {
  app: AppModule
  index: number
  /** No company selected: the card is shown but cannot be used. */
  noCompany?: boolean
  /** Shown when the user may set up apps; undefined hides "Set up". */
  onSetUp?: (app: AppModule) => void
}

const pill = 'inline-flex h-5 items-center gap-1.5 rounded-md px-2 text-[10px] leading-none font-medium'

export function AppCard({ app, index, noCompany, onSetUp }: Props) {
  const { t } = useTranslation()
  const fadeUp = useFadeUp()
  const reduceMotion = useReducedMotion()
  const { Icon, tint } = appVisual(app.key)
  const name = t(`apps.${app.key}.name`)
  const active = !noCompany && app.status === 'Active'
  const muted = noCompany || app.isComingSoon

  const status = noCompany ? null : app.isComingSoon ? (
    <span className={`${pill} bg-brand-50 text-brand-700`}>{t('status.ComingSoon')}</span>
  ) : active ? (
    <span className={`${pill} bg-emerald-50 text-emerald-700`}>
      <span aria-hidden="true" className="size-1.5 rounded-full bg-emerald-500" />
      {app.isAlwaysOn ? t('status.ActiveIncluded') : t('status.Active')}
    </span>
  ) : (
    <span className={`${pill} bg-slate-50 text-slate-500`}>{t(`status.${app.status}`)}</span>
  )

  const actionClass = 'focus-ring inline-flex items-center gap-1.5 rounded-md text-[11px] font-semibold'
  let action = null
  if (noCompany) action = <span className="text-[11px] text-slate-400">{t('apps.createCompanyFirst')}</span>
  else if (active)
    action = (
      <Link to={appPath(app.key)} aria-label={`${t('apps.open')}: ${name}`} className={`${actionClass} text-brand-600 hover:text-brand-700`}>
        {t('apps.open')}
        <ArrowRight size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
      </Link>
    )
  else if (!app.isComingSoon && !app.includedInPlan) action = <span className="text-[11px] text-slate-500">{t('apps.notInPlan')}</span>
  else if (!app.isComingSoon && onSetUp)
    action = (
      <button type="button" onClick={() => onSetUp(app)} aria-label={`${t('apps.setUp')}: ${name}`} className={`${actionClass} text-slate-700 hover:text-brand-600`}>
        {t('apps.setUp')}
        <ArrowRight size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
      </button>
    )
  else if (!app.isComingSoon) action = <span className="text-[11px] text-slate-400">{t('apps.askOwner')}</span>

  return (
    <motion.article
      {...fadeUp(index + 2)}
      whileHover={reduceMotion || !active ? undefined : { y: -2 }}
      aria-disabled={noCompany || undefined}
      className={`flex min-h-[136px] flex-col rounded-[14px] border border-line bg-white p-4 transition-colors ${active ? 'hover:border-gray-300 hover:shadow-sm' : ''}`}
    >
      <div className="flex items-start gap-3">
        <span aria-hidden="true" className={`flex size-9 shrink-0 items-center justify-center rounded-[10px] ${tint} ${muted ? 'opacity-60' : ''}`}>
          <Icon size={18} strokeWidth={1.75} />
        </span>
        <div className="min-w-0">
          <h3 className={`text-[13px] leading-5 font-semibold ${muted ? 'text-ink/60' : 'text-ink'}`}>{name}</h3>
          <p className="mt-0.5 line-clamp-2 text-[11px] text-slate-500">{t(`apps.${app.key}.description`)}</p>
        </div>
      </div>

      <div className="mt-auto flex min-h-5 items-center justify-between gap-3 pt-3">
        {status ?? <span />}
        {action}
      </div>
    </motion.article>
  )
}
