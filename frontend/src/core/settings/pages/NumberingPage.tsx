// Document numbering (spec 5.3): when the financial year starts, and per document type the prefix, the number of
// digits and whether the branch code and year appear, e.g. LD-BR1-2627-000123. Numbers restart each financial year.
import { Pencil } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNumberingRules, useUpdateFinancialYear, useUpdateNumberingRule, type NumberingRule } from '@/core/settings/companySettingsApi'
import { errorMessage } from '@/shared/forms'
import { isApiError } from '@/shared/api/client'
import { Button, Checkbox, FormError, IconButton, Modal, PageHeader, SelectField, Skeleton, Spinner, TextField, useToast } from '@/shared/ui'

const MONTHS = Array.from({ length: 12 }, (_, i) => i + 1)

export default function NumberingPage() {
  const { t, i18n } = useTranslation('settings')
  const toast = useToast()
  const rules = useNumberingRules()
  const updateYear = useUpdateFinancialYear()
  const [editing, setEditing] = useState<NumberingRule | null>(null)
  const startMonth = rules.data?.[0]?.financialYearStartMonth
  const monthName = (m: number) => new Intl.DateTimeFormat(i18n.resolvedLanguage, { month: 'long' }).format(new Date(2026, m - 1, 1))

  return (
    <section>
      <PageHeader title={t('numbering.title')} description={t('numbering.description')} />

      <div className="mb-5 flex flex-col gap-3 rounded-xl border border-line bg-white p-5 sm:flex-row sm:items-end">
        <div className="sm:w-64">
          <SelectField
            label={t('numbering.yearStart')}
            value={startMonth ?? ''}
            disabled={!startMonth || updateYear.isPending}
            onChange={(e) =>
              updateYear.mutate(Number(e.target.value), {
                onSuccess: () => toast.success(t('numbering.yearSaved')),
                onError: (error) => toast.error(errorMessage(t, error)),
              })
            }
          >
            {MONTHS.map((m) => (
              <option key={m} value={m}>
                {monthName(m)}
              </option>
            ))}
          </SelectField>
        </div>
        <p className="text-xs text-muted sm:pb-2">{startMonth === 1 ? t('numbering.calendarYear') : t('numbering.splitYear')}</p>
      </div>

      <div className="relative overflow-x-auto rounded-xl border border-line bg-white">
        <table className="w-full min-w-[560px] text-[13px]">
          <thead className="border-b border-line bg-gray-50/60 text-[11px] text-muted">
            <tr>
              <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('numbering.document')}</th>
              <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('numbering.prefix')}</th>
              <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('numbering.nextNumber')}</th>
              <th scope="col" className="px-4 py-2.5 text-end font-medium"><span className="sr-only">{t('actions')}</span></th>
            </tr>
          </thead>
          <tbody className="divide-y divide-line">
            {rules.isPending &&
              [0, 1, 2].map((i) => (
                <tr key={i}>
                  <td colSpan={4} className="px-4 py-3"><Skeleton className="h-5 w-2/3" /></td>
                </tr>
              ))}
            {rules.data?.map((rule) => (
              <tr key={rule.documentType}>
                <td className="px-4 py-3 font-medium text-ink">{t(`numbering.types.${rule.documentType}`, { defaultValue: rule.documentType })}</td>
                <td className="px-4 py-3 text-muted" dir="ltr">{rule.prefix}</td>
                <td className="px-4 py-3">
                  <code dir="ltr" className="rounded bg-gray-100 px-1.5 py-0.5 text-xs text-ink">{rule.example}</code>
                </td>
                <td className="px-4 py-3 text-end">
                  <IconButton label={t('numbering.edit', { name: t(`numbering.types.${rule.documentType}`, { defaultValue: rule.documentType }) })} onClick={() => setEditing(rule)}>
                    <Pencil size={15} strokeWidth={1.75} />
                  </IconButton>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {rules.isError && <FormError message={errorMessage(t, rules.error)} />}

      <RuleModal rule={editing} onClose={() => setEditing(null)} />
    </section>
  )
}

function RuleModal({ rule, onClose }: { rule: NumberingRule | null; onClose: () => void }) {
  const { t } = useTranslation('settings')
  return (
    <Modal open={!!rule} title={rule ? t('numbering.editTitle', { name: t(`numbering.types.${rule.documentType}`, { defaultValue: rule.documentType }) }) : ''} onClose={onClose}>
      {rule && <RuleForm key={rule.documentType} rule={rule} onDone={onClose} />}
    </Modal>
  )
}

function RuleForm({ rule, onDone }: { rule: NumberingRule; onDone: () => void }) {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const save = useUpdateNumberingRule()
  const [prefix, setPrefix] = useState(rule.prefix)
  const [padding, setPadding] = useState(rule.padding)
  const [branch, setBranch] = useState(rule.includeBranchCode)
  const [year, setYear] = useState(rule.includeFinancialYear)

  const clean = prefix.trim().toUpperCase()
  const prefixValid = /^[A-Z0-9]{1,10}$/.test(clean)
  // Built like the server's example: the head office's code and today's financial year.
  const example = [clean || '…', branch ? rule.headOfficeCode : null, year ? rule.currentFinancialYear : null, '1'.padStart(padding, '0')]
    .filter(Boolean)
    .join('-')
  const serverError = save.isError && isApiError(save.error) ? (save.error.fieldError('prefix') ?? errorMessage(t, save.error)) : null

  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    if (!prefixValid) return
    save.mutate(
      { documentType: rule.documentType, prefix: clean, padding, includeBranchCode: branch, includeFinancialYear: year },
      {
        onSuccess: () => {
          toast.success(t('numbering.saved'))
          onDone()
        },
      },
    )
  }

  return (
    <form onSubmit={submit} noValidate className="space-y-4 text-ink">
      <FormError message={serverError} />
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <TextField
          label={t('numbering.prefix')}
          dir="ltr"
          maxLength={10}
          value={prefix}
          onChange={(e) => setPrefix(e.target.value.toUpperCase())}
          error={prefixValid ? undefined : t('numbering.prefixRule')}
          autoFocus
        />
        <SelectField label={t('numbering.digits')} value={padding} onChange={(e) => setPadding(Number(e.target.value))}>
          {[4, 5, 6, 7, 8].map((n) => (
            <option key={n} value={n}>
              {n}
            </option>
          ))}
        </SelectField>
      </div>
      <Checkbox label={t('numbering.includeBranch')} checked={branch} onChange={(e) => setBranch(e.target.checked)} />
      <Checkbox label={t('numbering.includeYear')} checked={year} onChange={(e) => setYear(e.target.checked)} />
      <p className="rounded-lg bg-gray-50 px-3 py-2 text-xs text-muted">
        {t('numbering.example')}{' '}
        <code dir="ltr" className="font-semibold text-ink">
          {example}
        </code>
      </p>
      <div className="flex justify-end gap-3 pt-1">
        <Button variant="outline" onClick={onDone} disabled={save.isPending}>
          {t('actions.cancel', { ns: 'common' })}
        </Button>
        <Button type="submit" disabled={!prefixValid || save.isPending}>
          {save.isPending && <Spinner />}
          {t('actions.save', { ns: 'common' })}
        </Button>
      </div>
    </form>
  )
}
