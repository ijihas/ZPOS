// "Create a new company" form: a company name plus the applications (modules) the company is connected to.
import { Check } from 'lucide-react'
import { useId, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Modal, Skeleton } from '@/shared/ui'
import type { Company } from '../data/types'
import { useAppCatalogue, useCreateCompany } from '../hooks/useDashboard'
import { appIcons, appTints } from './appVisuals'

type Props = { open: boolean; onClose: () => void; onCreated: (company: Company) => void }

export function CreateCompanyModal({ open, onClose, onCreated }: Props) {
  const { t } = useTranslation()
  const formId = useId()
  const nameId = useId()
  const nameErrorId = useId()
  const appsLabelId = useId()
  const appsErrorId = useId()
  const catalogue = useAppCatalogue(open)
  const create = useCreateCompany()
  const [name, setName] = useState('')
  const [selected, setSelected] = useState<string[]>([])
  const [submitted, setSubmitted] = useState(false)

  const apps = catalogue.data ?? []
  const requiresOf = (key: string) => apps.find((a) => a.key === key)?.requiresKeys ?? []
  const nameMissing = submitted && !name.trim()
  const appsMissing = submitted && selected.length === 0

  /** Selecting an app also selects what it requires; removing an app also removes apps that require it. */
  const toggle = (key: string) =>
    setSelected((current) =>
      current.includes(key)
        ? current.filter((k) => k !== key && !requiresOf(k).includes(key))
        : [...new Set([...current, key, ...requiresOf(key)])],
    )

  const close = () => {
    if (create.isPending) return
    setName('')
    setSelected([])
    setSubmitted(false)
    create.reset()
    onClose()
  }

  const submit = (e: FormEvent) => {
    e.preventDefault()
    setSubmitted(true)
    if (!name.trim() || selected.length === 0) return
    create.mutate(
      { name, appKeys: selected },
      {
        onSuccess: (company) => {
          onCreated(company)
          close()
        },
      },
    )
  }

  return (
    <Modal
      open={open}
      size="lg"
      title={t('create.title')}
      onClose={close}
      footer={
        <>
          <Button variant="outline" onClick={close} disabled={create.isPending}>
            {t('create.cancel')}
          </Button>
          <Button type="submit" form={formId} disabled={create.isPending}>
            {create.isPending ? t('create.creating') : t('create.submit')}
          </Button>
        </>
      }
    >
      <form id={formId} onSubmit={submit} noValidate className="space-y-5">
        <p>{t('create.body')}</p>

        <div>
          <label htmlFor={nameId} className="block text-[13px] font-medium text-ink">
            {t('create.nameLabel')}
          </label>
          <input
            id={nameId}
            type="text"
            value={name}
            onChange={(e) => setName(e.target.value)}
            placeholder={t('create.namePlaceholder')}
            aria-invalid={nameMissing}
            aria-describedby={nameMissing ? nameErrorId : undefined}
            autoComplete="organization"
            className={`mt-1.5 h-9 w-full rounded-lg border bg-white px-3 text-[13px] text-ink placeholder:text-muted focus:ring-2 focus:outline-none ${
              nameMissing ? 'border-red-400 focus:border-red-500 focus:ring-red-100' : 'border-line hover:border-gray-300 focus:border-brand-500 focus:ring-brand-100'
            }`}
          />
          {nameMissing && (
            <p id={nameErrorId} className="mt-1 text-xs text-red-600">
              {t('create.nameRequired')}
            </p>
          )}
        </div>

        <fieldset aria-describedby={appsMissing ? appsErrorId : undefined}>
          <legend id={appsLabelId} className="text-[13px] font-medium text-ink">
            {t('create.appsLabel')}
          </legend>
          <p className="mt-0.5 text-xs text-muted">{t('create.appsHint')}</p>

          <div className="mt-2.5 grid grid-cols-1 gap-2 sm:grid-cols-2">
            {catalogue.isPending
              ? Array.from({ length: 6 }, (_, i) => <Skeleton key={i} className="h-[58px] rounded-lg" />)
              : apps.map((app) => {
                  const Icon = appIcons[app.icon]
                  const checked = selected.includes(app.key)
                  return (
                    <label
                      key={app.key}
                      className={`relative flex cursor-pointer items-start gap-3 rounded-lg border p-3 transition-colors has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-brand-500 has-[:focus-visible]:ring-offset-2 ${
                        checked ? 'border-brand-500 bg-brand-50/50' : 'border-line hover:border-gray-300'
                      }`}
                    >
                      <input type="checkbox" className="sr-only" checked={checked} onChange={() => toggle(app.key)} />
                      <span aria-hidden="true" className={`flex size-8 shrink-0 items-center justify-center rounded-lg ${appTints[app.tint]}`}>
                        <Icon size={16} strokeWidth={1.75} />
                      </span>
                      <span className="min-w-0 flex-1 pe-5">
                        <span className="block text-[13px] font-semibold text-ink">{t(`apps.${app.key}.name`)}</span>
                        <span className="block text-xs text-muted">
                          {app.requiresKeys.length > 0
                            ? t('create.includes', { name: app.requiresKeys.map((k) => t(`apps.${k}.name`)).join(', ') })
                            : t(`apps.${app.key}.description`)}
                        </span>
                      </span>
                      <span
                        aria-hidden="true"
                        className={`absolute end-3 top-3 flex size-4 items-center justify-center rounded border ${
                          checked ? 'border-brand-600 bg-brand-600 text-white' : 'border-gray-300 bg-white'
                        }`}
                      >
                        {checked && <Check size={12} strokeWidth={3} />}
                      </span>
                    </label>
                  )
                })}
          </div>
          {appsMissing && (
            <p id={appsErrorId} className="mt-1.5 text-xs text-red-600">
              {t('create.appsRequired')}
            </p>
          )}
        </fieldset>

        {create.isError && (
          <p role="alert" className="text-xs text-red-600">
            {t('create.failed')}
          </p>
        )}
      </form>
    </Modal>
  )
}
