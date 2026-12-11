// Application Launcher (route "/"): pick a company and open its enabled applications, or create a company with its apps.
import { Building2, Plus, Search } from 'lucide-react'
import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { selectCompany, useMe } from '@/core/auth/api'
import { useSession } from '@/shared/api/session'
import { Button, TopBar } from '@/shared/ui'
import { ApplicationsGrid } from './components/ApplicationsGrid'
import { CompanyCard } from './components/CompanyCard'
import { WelcomeHeader } from './components/WelcomeHeader'
import type { Company } from './data/types'
import { useCompanyModules, useMyCompanies } from './hooks/useDashboard'

// Notifications are not built yet (spec: later phase).
const UNREAD_NOTIFICATIONS = 0

export default function ApplicationLauncherPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const session = useSession()
  const me = useMe()
  const companies = useMyCompanies()
  const [selectedId, setSelectedId] = useState<string | undefined>(session?.companyId ?? undefined)
  const [switchError, setSwitchError] = useState<string | null>(null)
  const [appQuery, setAppQuery] = useState('')

  const list = companies.data ?? []
  const selected = list.find((c) => c.id === selectedId) ?? list[0]
  const modules = useCompanyModules(selected?.id)
  // A business that signed up is greeted by its name; staff by their own.
  const fullName = me.data?.fullName ?? ''

  /** The company's apps need a token for that company: switch the session to it. */
  const switchTo = (id: string) => {
    setSelectedId(id)
    setSwitchError(null)
    if (session?.companyId === id) return
    selectCompany(queryClient, id).catch((error: unknown) => setSwitchError(String(error instanceof Error ? error.message : error)))
  }

  // Signed in without a company yet: start in the first one.
  const firstId = list[0]?.id
  const hasCompany = !!session?.companyId
  useEffect(() => {
    if (!firstId || hasCompany) return
    selectCompany(queryClient, firstId).catch((error: unknown) => setSwitchError(error instanceof Error ? error.message : String(error)))
  }, [firstId, hasCompany, queryClient])

  const openCompany = (company: Company) => switchTo(company.id)
  const isEmpty = companies.isSuccess && list.length === 0

  return <>
    <div className="min-h-full bg-page">
      <TopBar userName={fullName} unreadNotifications={UNREAD_NOTIFICATIONS} current={t('topBar.launcher')}/>

      <main className="mx-auto max-w-[1280px] space-y-6 px-4 py-6 sm:px-6">
        <WelcomeHeader name={fullName} />

        {isEmpty ? (
          <EmptyState onCreate={() => navigate('/companies/new')} />
        ) : (
          <>
            <CompanyCard
              companies={list}
              selected={selected}
              loading={companies.isPending}
              onSelect={switchTo}
              onOpen={openCompany}
              onCreate={() => navigate('/companies/new')}
            />
            <div>
              <label className="mb-3 flex h-9 max-w-sm items-center gap-2 rounded-lg border border-line bg-white px-3 text-muted">
                <Search size={15}/>
                <input aria-label="Search applications" value={appQuery} onChange={event => setAppQuery(event.target.value)} placeholder={t('apps.searchPlaceholder')} className="w-full bg-transparent text-xs text-ink outline-none"/>
              </label>
              <ApplicationsGrid
                company={selected}
                apps={modules.data ?? []}
                loading={companies.isPending || modules.isPending}
                query={appQuery}
                onClearQuery={() => setAppQuery('')}
              />
            </div>
          </>
        )}

        {(companies.isError || switchError) && (
          <p role="alert" className="text-[13px] text-red-600">
            {switchError ?? (companies.error instanceof Error ? companies.error.message : String(companies.error))}
          </p>
        )}
      </main>

    </div>
  </>
}

function EmptyState({ onCreate }: { onCreate: () => void }) {
  const { t } = useTranslation()
  return (
    <section className="flex flex-col items-center rounded-xl border border-line bg-white px-6 py-12 text-center">
      <span aria-hidden="true" className="flex size-11 items-center justify-center rounded-[10px] bg-brand-50 text-brand-600">
        <Building2 size={20} strokeWidth={1.75} />
      </span>
      <h2 className="mt-3 text-base font-semibold text-ink">{t('company.emptyTitle')}</h2>
      <p className="mt-1 max-w-sm text-[13px] text-muted">{t('company.emptyBody')}</p>
      <Button className="mt-5" onClick={onCreate}>
        <Plus size={16} strokeWidth={2} aria-hidden="true" />
        {t('company.create')}
      </Button>
    </section>
  )
}
