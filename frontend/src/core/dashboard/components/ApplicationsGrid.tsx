// "Applications" for the selected company: the active apps first, then the other apps (not enabled or
// coming soon) in their own section. Skeletons while loading; the top bar search filters both.
import { LayoutGrid, SearchX } from 'lucide-react'
import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { Skeleton } from '@/shared/ui'
import type { AppModule, Company } from '../data/types'
import { AppCard } from './AppCard'

type Props = {
  company?: Company
  apps: AppModule[]
  loading: boolean
  /** Text from the top bar search; matches application name and description. */
  query?: string
  onClearQuery?: () => void
  onEnable?: (app: AppModule) => void
  enabling?: boolean
}

export function ApplicationsGrid({ company, apps, loading, query = '', onClearQuery, onEnable, enabling }: Props) {
  const { t } = useTranslation()
  const headingId = useId()
  const otherHeadingId = useId()
  const q = query.trim().toLocaleLowerCase()
  const matches = (a: AppModule) => !q || `${t(`apps.${a.key}.name`)} ${t(`apps.${a.key}.description`)} ${a.key}`.toLocaleLowerCase().includes(q)

  const active = apps.filter((a) => a.status === 'Active')
  // Available apps before "Coming soon" ones.
  const others = apps.filter((a) => a.status !== 'Active').sort((a, b) => Number(a.isComingSoon) - Number(b.isComingSoon))
  const visibleActive = active.filter(matches)
  const visibleOthers = others.filter(matches)
  const nothingMatches = q && visibleActive.length + visibleOthers.length === 0

  return (
    <div className="space-y-6">
      <section aria-labelledby={headingId}>
        <div className="mb-3 flex flex-col gap-1 sm:flex-row sm:items-baseline sm:justify-between">
          <div className="flex flex-wrap items-baseline gap-x-3 gap-y-1">
            <h2 id={headingId} className="text-lg font-bold text-ink">
              {t('apps.title')}
            </h2>
            {company && <span className="text-xs text-muted">{t('apps.forCompany', { name: company.name })}</span>}
          </div>
          {!loading && (
            <p className="text-xs text-muted" aria-live="polite">
              {q ? t('apps.searchResults', { count: visibleActive.length + visibleOthers.length, query: query.trim() }) : t('apps.summary', { count: active.length })}
            </p>
          )}
        </div>

        <div className="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3" aria-busy={loading}>
          {loading
            ? Array.from({ length: 3 }, (_, i) => <AppCardSkeleton key={i} />)
            : visibleActive.map((app, i) => <AppCard key={app.key} app={app} index={i} />)}
        </div>

        {!loading && active.length === 0 && !q && (
          <div className="flex flex-col items-center rounded-xl border border-dashed border-line bg-white px-6 py-10 text-center">
            <LayoutGrid size={20} strokeWidth={1.75} aria-hidden="true" className="text-muted" />
            <p className="mt-2 text-[13px] font-medium text-ink">{t('apps.noneEnabled')}</p>
          </div>
        )}
      </section>

      {!loading && visibleOthers.length > 0 && (
        <section aria-labelledby={otherHeadingId}>
          <h2 id={otherHeadingId} className="mb-3 text-[15px] font-semibold text-ink">
            {t('apps.otherTitle')}
          </h2>
          <div className="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3">
            {visibleOthers.map((app, i) => (
              <AppCard key={app.key} app={app} index={visibleActive.length + i} onEnable={onEnable} enabling={enabling} />
            ))}
          </div>
        </section>
      )}

      {!loading && nothingMatches && (
        <div className="flex flex-col items-center rounded-xl border border-dashed border-line bg-white px-6 py-10 text-center">
          <SearchX size={20} strokeWidth={1.75} aria-hidden="true" className="text-muted" />
          <p className="mt-2 text-[13px] font-medium text-ink">{t('apps.noMatches', { query: query.trim() })}</p>
          {onClearQuery && (
            <button type="button" onClick={onClearQuery} className="focus-ring mt-1 rounded text-[13px] font-medium text-brand-600 hover:text-brand-700">
              {t('apps.clearSearch')}
            </button>
          )}
        </div>
      )}
    </div>
  )
}

function AppCardSkeleton() {
  return (
    <div className="flex min-h-32 flex-col rounded-xl border border-line bg-white p-[18px]">
      <div className="flex gap-3">
        <Skeleton className="size-9 rounded-lg" />
        <div className="flex-1 space-y-2">
          <Skeleton className="h-4 w-1/2" />
          <Skeleton className="h-3 w-4/5" />
        </div>
      </div>
      <div className="mt-auto flex justify-between pt-3">
        <Skeleton className="h-5 w-16" />
        <Skeleton className="h-4 w-28" />
      </div>
    </div>
  )
}
