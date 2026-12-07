// Modules: every application with its status for the company; enable/disable where the plan and the
// dependency rules allow (the API checks both and explains a refusal).
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { appVisual } from '@/core/dashboard/components/appVisuals'
import type { AppModule } from '@/core/dashboard/data/types'
import { useCompanyModules, useToggleModule } from '@/core/dashboard/hooks/useDashboard'
import { errorMessage } from '@/shared/forms'
import { Button, ConfirmDialog, PageHeader, Skeleton, StatusBadge, useToast } from '@/shared/ui'

export default function ModulesPage() {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const modules = useCompanyModules()
  const toggle = useToggleModule()
  const [disabling, setDisabling] = useState<AppModule | null>(null)

  const appName = (key: string) => t(`apps.${key}.name`, { ns: 'dashboard' })

  const run = (app: AppModule, enable: boolean) =>
    toggle.mutate(
      { key: app.key, enable },
      {
        onSuccess: () => {
          toast.success(t(enable ? 'modules.enabled' : 'modules.disabled', { name: appName(app.key) }))
          setDisabling(null)
        },
        onError: (error) => toast.error(errorMessage(t, error)),
      },
    )

  return (
    <section>
      <PageHeader title={t('modules.title')} description={t('modules.description')} />
      <ul className="divide-y divide-line rounded-xl border border-line bg-white">
        {modules.isPending &&
          [0, 1, 2].map((i) => (
            <li key={i} className="px-5 py-4">
              <Skeleton className="h-9 w-2/3" />
            </li>
          ))}
        {modules.data?.map((app) => {
          const { Icon, tint } = appVisual(app.key)
          const active = app.status === 'Active'
          return (
            <li key={app.key} className="flex flex-col gap-3 px-5 py-4 sm:flex-row sm:items-center">
              <div className="flex min-w-0 flex-1 items-center gap-3">
                <span aria-hidden="true" className={`flex size-9 shrink-0 items-center justify-center rounded-lg ${tint} ${active ? '' : 'opacity-60'}`}>
                  <Icon size={18} strokeWidth={1.75} />
                </span>
                <div className="min-w-0">
                  <p className="text-[13px] font-semibold text-ink">{appName(app.key)}</p>
                  <p className="text-xs text-muted">
                    {app.requiresKeys.length > 0
                      ? t('modules.requires', { names: app.requiresKeys.map(appName).join(', ') })
                      : t(`apps.${app.key}.description`, { ns: 'dashboard' })}
                  </p>
                </div>
              </div>
              <div className="flex items-center gap-3 sm:justify-end">
                {app.isComingSoon ? (
                  <StatusBadge tone="info" label={t('status.ComingSoon', { ns: 'dashboard' })} />
                ) : (
                  <>
                    <StatusBadge
                      tone={active ? 'success' : 'neutral'}
                      label={t(active && app.isAlwaysOn ? 'status.ActiveIncluded' : `status.${app.status}`, { ns: 'dashboard' })}
                    />
                    {active && app.isAlwaysOn ? (
                      <span className="text-xs text-muted">{t('modules.alwaysOn')}</span>
                    ) : active ? (
                      <Button size="sm" variant="outline" disabled={toggle.isPending} onClick={() => setDisabling(app)}>
                        {t('modules.disable')}
                      </Button>
                    ) : app.includedInPlan ? (
                      <Button size="sm" disabled={toggle.isPending} onClick={() => run(app, true)}>
                        {t('modules.enable')}
                      </Button>
                    ) : (
                      <span className="text-xs text-muted">{t('apps.notInPlan', { ns: 'dashboard' })}</span>
                    )}
                  </>
                )}
              </div>
            </li>
          )
        })}
      </ul>

      <ConfirmDialog
        open={!!disabling}
        danger
        title={t('modules.disableTitle', { name: disabling ? appName(disabling.key) : '' })}
        body={t('modules.disableBody')}
        confirmLabel={t('modules.disable')}
        busy={toggle.isPending}
        onClose={() => setDisabling(null)}
        onConfirm={() => disabling && run(disabling, false)}
      />
    </section>
  )
}
