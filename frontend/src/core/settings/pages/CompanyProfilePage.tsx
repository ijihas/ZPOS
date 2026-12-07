// Company profile (read-only for now): identity, industry, country, currency, timezone, tax, address and the head office.
// Editing these comes with company settings in Phase 3.
import { useTranslation } from 'react-i18next'
import { useBranches } from '@/core/settings/api'
import { useCurrentCompany } from '@/core/dashboard/hooks/useDashboard'
import { PageHeader, Skeleton, StatusBadge } from '@/shared/ui'

export default function CompanyProfilePage() {
  const { t } = useTranslation('settings')
  const company = useCurrentCompany()
  const branches = useBranches()
  const c = company.data
  const headOffice = branches.data?.find((b) => b.isHeadOffice)

  const rows: [string, string | undefined][] = c
    ? [
        [t('company.name'), c.name],
        [t('company.code'), c.code],
        [t('company.industry'), c.industry ? t(`industries.${c.industry}`, { ns: 'companies', defaultValue: c.industry }) : undefined],
        [t('company.country'), t(`countries.${c.country}`, { ns: 'companies', defaultValue: c.country })],
        [t('company.currency'), c.currency],
        [t('company.timezone'), c.timezone],
        [t('company.taxMode'), t(`taxModes.${c.taxMode}`)],
        [t('company.taxNumber'), c.taxRegistrationNo ?? undefined],
        [t('company.address'), c.address ?? undefined],
        [t('company.language'), c.defaultLanguage === 'ar' ? 'العربية' : 'English'],
        [t('company.headOffice'), headOffice ? `${headOffice.name} (${headOffice.code})` : undefined],
      ]
    : []

  return (
    <section>
      <PageHeader title={t('company.title')} description={t('company.readOnlyNote')} />
      <div className="rounded-xl border border-line bg-white">
        <div className="flex items-center justify-between gap-3 border-b border-line px-5 py-4">
          {c ? <p className="text-[15px] font-semibold text-ink">{c.name}</p> : <Skeleton className="h-5 w-48" />}
          {c && <StatusBadge tone={c.status === 'Active' ? 'success' : 'warning'} label={t(`status.${c.status}`, { ns: 'dashboard' })} />}
        </div>
        <dl className="grid grid-cols-1 gap-x-8 gap-y-4 px-5 py-5 sm:grid-cols-2 lg:grid-cols-3">
          {company.isPending
            ? Array.from({ length: 6 }, (_, i) => (
                <div key={i} className="space-y-1.5">
                  <Skeleton className="h-3 w-20" />
                  <Skeleton className="h-4 w-36" />
                </div>
              ))
            : rows.map(([label, value]) => (
                <div key={label}>
                  <dt className="text-[11px] text-muted">{label}</dt>
                  <dd className="mt-0.5 text-[13px] text-ink">{value ?? '—'}</dd>
                </div>
              ))}
        </dl>
      </div>
    </section>
  )
}
