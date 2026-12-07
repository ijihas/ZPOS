// "Choose a Company" card: picker + actions, then the selected company's summary row (industry, plan/trial, role, apps),
// or, before the first company exists, "Create your first company".
import { motion } from 'framer-motion'
import { Building2, Plus, Users } from 'lucide-react'
import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Skeleton, StatusBadge } from '@/shared/ui'
import type { Company } from '../data/types'
import { CompanySelect } from './CompanySelect'
import { useFadeUp } from './motion'

type Props = {
  companies: Company[]
  selected?: Company
  loading: boolean
  onSelect: (companyId: string) => void
  onOpen: (company: Company) => void
  onCreate: () => void
  /** True while the chosen company is being selected (token exchange). */
  switching?: boolean
}

export function CompanyCard({ companies, selected, loading, onSelect, onOpen, onCreate, switching }: Props) {
  const { t } = useTranslation()
  const titleId = useId()
  const fadeUp = useFadeUp()
  const isEmpty = !loading && companies.length === 0

  return (
    <motion.section {...fadeUp(1)} aria-labelledby={titleId} className="rounded-[14px] border border-line bg-white">
      <div className="flex flex-col gap-3 border-b border-line px-4 py-4 sm:px-6 lg:flex-row lg:items-center lg:justify-between">
        <h2 id={titleId} className="text-[15px] font-semibold text-ink">
          {t('company.title')}
        </h2>
        <div className="flex flex-col gap-3 sm:flex-row sm:flex-wrap sm:items-center">
          <CompanySelect companies={companies} selectedId={selected?.id} onSelect={onSelect} disabled={loading || isEmpty} />
          <div className="flex flex-wrap gap-3">
            <Button variant="outline" className="flex-1 sm:flex-none" disabled={!selected || switching || selected.status !== 'Active'} onClick={() => selected && onOpen(selected)}>
              {t('company.open')}
            </Button>
            <Button className="flex-1 sm:flex-none" onClick={onCreate}>
              <Plus size={16} strokeWidth={2} aria-hidden="true" />
              {t('company.create')}
            </Button>
          </div>
        </div>
      </div>

      <div className="px-4 py-5 sm:px-6">
        {isEmpty ? <NoCompany onCreate={onCreate} /> : loading || switching || !selected ? <CompanyRowSkeleton /> : <CompanyRow company={selected} />}
      </div>
    </motion.section>
  )
}

function CompanyRow({ company }: { company: Company }) {
  const { t } = useTranslation()

  const subscription = company.subscription
  const plan = !subscription
    ? t('company.noPlan')
    : subscription.status === 'Trial' && subscription.daysLeft != null
      ? t('company.trialDaysLeft', { plan: subscription.planName, count: subscription.daysLeft })
      : subscription.planName

  const facts = [
    { label: t('company.industry'), value: company.industry ? t(`industries.${company.industry}`, { ns: 'companies' }) : t('company.notSet') },
    { label: t('company.plan'), value: plan },
    { label: t('company.yourRole'), value: t(`roles.${company.role}`, { defaultValue: company.role }) },
    { label: t('company.activeApps'), value: String(company.activeAppCount) },
  ]

  return (
    <div className="flex flex-col gap-4 xl:flex-row xl:items-center xl:gap-6">
      <div className="flex min-w-0 items-center gap-3 xl:w-72 xl:shrink-0">
        <CompanyLogo company={company} />
        <div className="min-w-0">
          <p className="truncate text-lg font-semibold text-ink">{company.name}</p>
          <p className="text-xs text-muted">{t('company.code', { code: company.code })}</p>
        </div>
      </div>

      <dl className="grid grid-cols-2 gap-x-6 gap-y-4 sm:grid-cols-4 xl:flex xl:gap-0">
        {facts.map((fact) => (
          <div key={fact.label} className="xl:border-s xl:border-line xl:px-6">
            <dt className="text-[11px] text-muted">{fact.label}</dt>
            <dd className="mt-0.5 text-[13px] text-ink">{fact.value}</dd>
          </div>
        ))}
      </dl>

      <div className="flex flex-wrap items-center gap-3 xl:ms-auto">
        <span className="inline-flex h-8 items-center gap-1.5 rounded-lg border border-line px-3 text-[13px] text-ink">
          <Users size={14} strokeWidth={1.75} aria-hidden="true" className="text-muted" />
          <span>
            <strong className="font-semibold">{company.activeUserCount}</strong> {t('company.activeUsers', { count: company.activeUserCount })}
          </span>
        </span>
        <StatusBadge tone={company.status === 'Active' ? 'success' : 'warning'} label={t(`status.${company.status}`)} />
      </div>
    </div>
  )
}

function NoCompany({ onCreate }: { onCreate: () => void }) {
  const { t } = useTranslation()
  return (
    <div className="flex flex-col items-center py-4 text-center">
      <span aria-hidden="true" className="flex size-11 items-center justify-center rounded-[10px] bg-brand-50 text-brand-600">
        <Building2 size={20} strokeWidth={1.75} />
      </span>
      <h3 className="mt-3 text-[15px] font-semibold text-ink">{t('company.emptyTitle')}</h3>
      <p className="mt-1 max-w-md text-xs text-slate-500">{t('company.emptyBody')}</p>
      <Button className="mt-4" onClick={onCreate}>
        <Plus size={16} strokeWidth={2} aria-hidden="true" />
        {t('company.create')}
      </Button>
    </div>
  )
}

function CompanyLogo({ company }: { company: Company }) {
  if (company.logoUrl) {
    return <img src={company.logoUrl} alt="" className="size-11 shrink-0 rounded-[10px] border border-line object-cover" />
  }
  const initials = company.name
    .split(/\s+/)
    .map((w) => w[0])
    .slice(0, 2)
    .join('')
    .toUpperCase()
  return (
    <span aria-hidden="true" className="flex size-11 shrink-0 items-center justify-center rounded-[10px] bg-brand-50 text-[15px] font-semibold text-brand-700">
      {initials}
    </span>
  )
}

function CompanyRowSkeleton() {
  return (
    <div className="flex flex-col gap-4 xl:flex-row xl:items-center xl:gap-6" aria-busy="true">
      <div className="flex items-center gap-3 xl:w-72">
        <Skeleton className="size-11 rounded-[10px]" />
        <div className="space-y-2">
          <Skeleton className="h-5 w-44" />
          <Skeleton className="h-4 w-32" />
        </div>
      </div>
      <div className="flex flex-wrap gap-6">
        {[0, 1, 2].map((i) => (
          <div key={i} className="space-y-2">
            <Skeleton className="h-3 w-20" />
            <Skeleton className="h-4 w-28" />
          </div>
        ))}
      </div>
      <div className="flex gap-3 xl:ms-auto">
        <Skeleton className="h-8 w-32 rounded-lg" />
        <Skeleton className="h-5 w-14" />
      </div>
    </div>
  )
}
