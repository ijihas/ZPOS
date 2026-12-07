// Application Launcher (route "/", Figma launcher): choose a company (exchanges the token for that company), see
// its applications and open or set one up, or create a company in a modal. Before the first company exists the
// company card invites the user to create one and the app cards show disabled.
import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { useShellUser } from '@/app/shell/useShellUser'
import { useMe, useSelectCompany } from '@/core/auth/api'
import { CreateCompanyModal } from '@/core/companies/CreateCompanyModal'
import { usePermission, useSession } from '@/shared/api/session'
import { errorMessage } from '@/shared/forms'
import { ConfirmDialog, TopBar, useToast } from '@/shared/ui'
import { ApplicationsGrid } from './components/ApplicationsGrid'
import { appPath } from './components/appVisuals'
import { CompanyCard } from './components/CompanyCard'
import { WelcomeHeader } from './components/WelcomeHeader'
import type { AppModule } from './data/types'
import { useCompanyModules, useModuleCatalogue, useMyCompanies, useToggleModule } from './hooks/useDashboard'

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
  const [creating, setCreating] = useState(false)
  const [settingUp, setSettingUp] = useState<AppModule | null>(null)

  const list = companies.data ?? []
  const selected = list.find((c) => c.id === session?.companyId)
  const noCompany = companies.isSuccess && list.length === 0
  const catalogue = useModuleCatalogue(noCompany)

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
    void navigate(firstApp ? appPath(firstApp.key) : '/settings')
  }

  const confirmSetUp = () => {
    if (!settingUp) return
    const name = t(`apps.${settingUp.key}.name`)
    toggleModule.mutate(
      { key: settingUp.key, enable: true },
      {
        onSuccess: () => toast.success(t('apps.setupDone', { name })),
        onError: (error) => toast.error(errorMessage(t, error)),
        onSettled: () => setSettingUp(null),
      },
    )
  }

  const name = me.data ? (me.data.businessName ?? me.data.fullName) : undefined
  const apps = noCompany ? (catalogue.data ?? []) : (modules.data ?? [])
  const appsLoading = noCompany ? catalogue.isPending : companies.isPending || switching || (!!session?.companyId && modules.isPending)

  return (
    <div className="min-h-full bg-[#f7f9fc]">
      <TopBar user={shellUser} current={t('topBar.launcher')} search={{ value: appQuery, onChange: setAppQuery, placeholder: t('apps.searchPlaceholder') }} />

      <main className="mx-auto max-w-[1392px] space-y-6 px-4 py-6 sm:px-6">
        <WelcomeHeader name={name} timeZone={selected?.timezone} />

        <CompanyCard
          companies={list}
          selected={selected}
          loading={companies.isPending}
          switching={switching}
          onSelect={choose}
          onOpen={openCompany}
          onCreate={() => setCreating(true)}
        />

        {selected?.status === 'Suspended' ? (
          <p role="alert" className="rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-[13px] text-amber-800">
            {t('company.suspendedNotice')}
          </p>
        ) : (
          <ApplicationsGrid
            company={selected}
            apps={apps}
            loading={appsLoading}
            noCompany={noCompany}
            query={appQuery}
            onClearQuery={() => setAppQuery('')}
            onSetUp={canManageModules ? setSettingUp : undefined}
          />
        )}

        {companies.isError && (
          <p role="alert" className="text-[13px] text-red-600">
            {errorMessage(t, companies.error)}
          </p>
        )}
      </main>

      <CreateCompanyModal open={creating} onClose={() => setCreating(false)} />
      <ConfirmDialog
        open={!!settingUp}
        title={settingUp ? t('apps.setupTitle', { name: t(`apps.${settingUp.key}.name`) }) : ''}
        body={settingUp ? t('apps.setupBody', { name: t(`apps.${settingUp.key}.name`), company: selected?.name ?? '' }) : ''}
        confirmLabel={t('apps.setupConfirm')}
        busy={toggleModule.isPending}
        onConfirm={confirmSetUp}
        onClose={() => setSettingUp(null)}
      />
    </div>
  )
}
