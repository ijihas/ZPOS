// Subscription (read-only): plan, status, trial days left, period and usage against the plan's limits.
// Plans are changed by the platform admin for now; online payment comes later (spec 4.6).
import { CalendarClock } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useCurrentCompany } from '@/core/dashboard/hooks/useDashboard'
import { useSubscription } from '@/core/settings/api'
import { errorMessage } from '@/shared/forms'
import { PageHeader, Skeleton, StatusBadge } from '@/shared/ui'
import { formatDate, formatNumber, localeFor } from '@/shared/utils/format'

const statusTone = { Trial: 'info', Active: 'success', PastDue: 'warning', Cancelled: 'danger' } as const

export default function SubscriptionPage() {
  const { t, i18n } = useTranslation('settings')
  const subscription = useSubscription()
  const company = useCurrentCompany()
  const lang = i18n.resolvedLanguage
  const tz = company.data?.timezone
  const data = subscription.data

  if (subscription.isError) {
    return (
      <section>
        <PageHeader title={t('subscription.title')} />
        <p role="alert" className="text-[13px] text-red-600">{errorMessage(t, subscription.error)}</p>
      </section>
    )
  }

  const s = data?.subscription
  const price = company.data && data ? data.plan.monthlyPrices[company.data.currency] : undefined

  return (
    <section>
      <PageHeader title={t('subscription.title')} description={t('subscription.description')} />

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-[1.2fr_1fr]">
        <div className="rounded-xl border border-line bg-white p-5">
          {!data || !s ? (
            <div className="space-y-3">
              <Skeleton className="h-6 w-40" />
              <Skeleton className="h-4 w-64" />
            </div>
          ) : (
            <>
              <div className="flex flex-wrap items-center gap-2">
                <h2 className="text-lg font-bold text-ink">{s.planName}</h2>
                <StatusBadge tone={statusTone[s.status]} label={t(`subscriptionStatus.${s.status}`)} />
              </div>
              {price != null && company.data && (
                <p className="mt-1 text-[13px] text-muted">
                  {t('subscription.price', {
                    price: new Intl.NumberFormat(localeFor(lang), { style: 'currency', currency: company.data.currency }).format(price),
                  })}
                </p>
              )}
              {s.status === 'Trial' && s.daysLeft != null && (
                <p className="mt-4 flex items-center gap-2 rounded-lg bg-brand-50 px-3 py-2 text-[13px] text-brand-800">
                  <CalendarClock size={16} strokeWidth={1.75} aria-hidden="true" />
                  {t('subscription.trialLeft', { count: s.daysLeft })}
                </p>
              )}
              <dl className="mt-4 grid grid-cols-2 gap-4">
                <div>
                  <dt className="text-[11px] text-muted">{t('subscription.starts')}</dt>
                  <dd className="mt-0.5 text-[13px] text-ink">{formatDate(s.startsAt, lang, tz)}</dd>
                </div>
                <div>
                  <dt className="text-[11px] text-muted">{t('subscription.ends')}</dt>
                  <dd className="mt-0.5 text-[13px] text-ink">{s.endsAt ? formatDate(s.endsAt, lang, tz) : t('subscription.noEnd')}</dd>
                </div>
              </dl>
              <p className="mt-5 border-t border-line pt-4 text-xs text-muted">{t('subscription.changeNote')}</p>
            </>
          )}
        </div>

        <div className="rounded-xl border border-line bg-white p-5">
          <h2 className="text-[15px] font-semibold text-ink">{t('subscription.usage')}</h2>
          {data ? (
            <div className="mt-4 space-y-4">
              <Usage label={t('subscription.branches')} used={data.usage.branches} max={data.plan.maxBranches} lang={lang} />
              <Usage label={t('subscription.users')} used={data.usage.activeUsers} max={data.plan.maxUsers} lang={lang} />
              <div>
                <p className="text-[11px] text-muted">{t('subscription.apps')}</p>
                <p className="mt-0.5 text-[13px] text-ink">{data.plan.allowedModuleKeys.map((k) => t(`apps.${k}.name`, { ns: 'dashboard' })).join(', ')}</p>
              </div>
            </div>
          ) : (
            <div className="mt-4 space-y-3">
              <Skeleton className="h-8 w-full" />
              <Skeleton className="h-8 w-full" />
            </div>
          )}
        </div>
      </div>
    </section>
  )
}

function Usage({ label, used, max, lang }: { label: string; used: number; max: number; lang?: string }) {
  const { t } = useTranslation('settings')
  const ratio = max > 0 ? Math.min(1, used / max) : 0
  return (
    <div>
      <div className="flex items-baseline justify-between text-[13px]">
        <span className="text-ink">{label}</span>
        <span className="text-muted">{t('subscription.usedOf', { used: formatNumber(used, lang), max: formatNumber(max, lang) })}</span>
      </div>
      <div
        role="progressbar"
        aria-label={label}
        aria-valuenow={used}
        aria-valuemin={0}
        aria-valuemax={max}
        className="mt-1.5 h-1.5 overflow-hidden rounded-full bg-gray-100"
      >
        <div className={`h-full rounded-full ${ratio >= 1 ? 'bg-amber-500' : 'bg-brand-600'}`} style={{ width: `${ratio * 100}%` }} />
      </div>
    </div>
  )
}
