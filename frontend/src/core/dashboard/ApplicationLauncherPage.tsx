// Application Launcher (route "/"): choose a company (exchanges the token for that company), see its
// applications and open one, or create another company (onboarding wizard).
import { Building2, Plus } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { useMe, useSelectCompany } from '@/core/auth/api'
import { useShellUser } from '@/app/shell/useShellUser'
import { usePermission, useSession } from '@/shared/api/session'
import { errorMessage } from '@/shared/forms'
import { Button, TopBar, useToast } from '@/shared/ui'
import { ApplicationsGrid } from './components/ApplicationsGrid'
import { appPath } from './components/appVisuals'
import { CompanyCard } from './components/CompanyCard'
import { WelcomeHeader } from './components/WelcomeHeader'
import type { AppModule } from './data/types'
import { useCompanyModules, useMyCompanies, useToggleModule } from './hooks/useDashboard'

export default function ApplicationLauncherPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const toast = useToast()
  const session = useSession()
  const me = useMe()
  const shellUser = useShellUser()
  const companies = useMyCompanies()
  const modules = useCompanyModules()
  const toggleModule = useToggleModule()
  const canManageModules = usePermission('modules.manage')
  const select = useSelectCompany()
  const switching = select.isPending
  const [appQuery, setAppQuery] = useState('')

  const list = companies.data ?? []
  const selected = list.find((c) => c.id === session?.companyId)
  const isEmpty = companies.isSuccess && list.length === 0

  const choose = (companyId: string) => {
    if (companyId === session?.companyId) return
    select.mutate({ companyId }, { onError: (error) => toast.error(errorMessage(t, error)) })
  }

  // No company in the token yet (fresh login): pick the first active one so its apps can load.
  const autoSelected = useRef(false)
  useEffect(() => {
    if (autoSelected.current || !companies.isSuccess || session?.companyId) return
    const first = list.find((c) => c.status === 'Active')
    if (!first) return
    autoSelected.current = true
    choose(first.id)
  })

  const openCompany = () => {
    const firstApp = modules.data?.find((m) => m.status === 'Active')
    navigate(firstApp ? appPath(firstApp.key) : '/settings')
  }

  const enable = (app: AppModule) =>
    toggleModule.mutate(
      { key: app.key, enable: true },
      {
        onSuccess: () => toast.success(t('apps.enabled', { name: t(`apps.${app.key}.name`) })),
        onError: (error) => toast.error(errorMessage(t, error)),
      },
    )

  return (
    <div className="min-h-full bg-page">
      <TopBar
        user={shellUser}
        current={t('topBar.launcher')}
        search={isEmpty ? undefined : { value: appQuery, onChange: setAppQuery, placeholder: t('apps.searchPlaceholder') }}
      />

      <main className="mx-auto max-w-[1280px] space-y-6 px-4 py-6 sm:px-6">
        <WelcomeHeader name={me.data?.fullName.split(' ')[0]} timeZone={selected?.timezone} />

        {isEmpty ? (
          <EmptyCompanies onCreate={() => navigate('/onboarding')} />
        ) : (
          <>
            <CompanyCard
              companies={list}
              selected={selected}
              loading={companies.isPending}
              switching={switching}
              onSelect={choose}
              onOpen={openCompany}
              onCreate={() => navigate('/onboarding')}
            />
            {selected?.status === 'Suspended' ? (
              <p role="alert" className="rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-[13px] text-amber-800">
                {t('company.suspendedNotice')}
              </p>
            ) : (
              <ApplicationsGrid
                company={selected}
                apps={modules.data ?? []}
                loading={companies.isPending || switching || (!!session?.companyId && modules.isPending)}
                query={appQuery}
                onClearQuery={() => setAppQuery('')}
                onEnable={canManageModules ? enable : undefined}
                enabling={toggleModule.isPending}
              />
            )}
          </>
        )}

        {companies.isError && (
          <p role="alert" className="text-[13px] text-red-600">
            {errorMessage(t, companies.error)}
          </p>
        )}
      </main>
    </div>
  )
}

function EmptyCompanies({ onCreate }: { onCreate: () => void }) {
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
