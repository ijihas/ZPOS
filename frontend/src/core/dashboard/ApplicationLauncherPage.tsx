// Application Launcher (route "/"): pick a company and open its enabled applications, or create a company with its apps.
import { Building2, Plus, Search } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { Button, TopBar } from '@/shared/ui'
import { ApplicationsGrid } from './components/ApplicationsGrid'
import { CompanyCard } from './components/CompanyCard'
import { WelcomeHeader } from './components/WelcomeHeader'
import type { Company } from './data/types'
import { useCompanyModules, useMyCompanies } from './hooks/useDashboard'

// Placeholder identity until auth is wired in.
const USER = { firstName: 'Admin', fullName: 'Admin User' }
const UNREAD_NOTIFICATIONS = 3

export default function ApplicationLauncherPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const companies = useMyCompanies()
  const [selectedId, setSelectedId] = useState<string>()
  const [appQuery, setAppQuery] = useState('')

  const list = companies.data ?? []
  const selected = list.find((c) => c.id === selectedId) ?? list[0]
  const modules = useCompanyModules(selected?.id)

  const openCompany = (company: Company) => console.info('[launcher] open company', company.code, company.id)
  const isEmpty = companies.isSuccess && list.length === 0

  return <>
    <div className="min-h-full bg-page">
      <TopBar userName={USER.fullName} unreadNotifications={UNREAD_NOTIFICATIONS} current={t('topBar.launcher')}/>

      <main className="mx-auto max-w-[1280px] space-y-6 px-4 py-6 sm:px-6">
        <WelcomeHeader name={USER.firstName} />

        {isEmpty ? (
          <EmptyState onCreate={() => navigate('/companies/new')} />
        ) : (
          <>
            <CompanyCard
              companies={list}
              selected={selected}
              loading={companies.isPending}
              onSelect={setSelectedId}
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

        {companies.isError && (
          <p role="alert" className="text-[13px] text-red-600">
            {String(companies.error)}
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
