// One customer (spec 5.4): contact and tax details, addresses, notes, credit (balance, limit, what is left; the limit
// is changed by roles with customers.credit_limit) and order history (a placeholder until modules record orders).
import { ArrowLeft, History, Mail, MapPin, Pencil, Phone, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { useCountries } from '@/core/companies/api'
import { useCurrentCompany } from '@/core/dashboard/hooks/useDashboard'
import { usePermission } from '@/shared/api/session'
import { isApiError } from '@/shared/api/client'
import { errorMessage } from '@/shared/forms'
import { Button, ConfirmDialog, EmptyState, FormError, Modal, PageHeader, Skeleton, Spinner, StatusBadge, TextField, useToast } from '@/shared/ui'
import { formatDate, formatMoney } from '@/shared/utils/format'
import { displayPhone, useCustomer, useDeleteCustomer, useUpdateCreditLimit, type Customer } from './api'
import { CustomerFormModal } from './CustomerFormModal'

export default function CustomerDetailPage() {
  const { t } = useTranslation('customers')
  const { id = '' } = useParams()
  const customer = useCustomer(id)

  if (customer.isPending) return <Skeleton className="h-72 w-full rounded-xl" />
  if (customer.isError)
    return (
      <div className="space-y-4">
        <BackLink />
        {isApiError(customer.error) && customer.error.status === 404 ? (
          <EmptyState icon={MapPin} title={t('detail.notFound')} />
        ) : (
          <FormError message={errorMessage(t, customer.error)} />
        )}
      </div>
    )
  return <Detail customer={customer.data} />
}

function BackLink() {
  const { t } = useTranslation('customers')
  return (
    <Link to="/customers" className="focus-ring inline-flex items-center gap-1.5 rounded text-[13px] text-muted hover:text-ink">
      <ArrowLeft size={15} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
      {t('detail.back')}
    </Link>
  )
}

function Detail({ customer: c }: { customer: Customer }) {
  const { t, i18n } = useTranslation('customers')
  const navigate = useNavigate()
  const toast = useToast()
  const company = useCurrentCompany()
  const canManage = usePermission('customers.manage')
  const canSetLimit = usePermission('customers.credit_limit')
  const remove = useDeleteCustomer()
  const [editing, setEditing] = useState(false)
  const [deleting, setDeleting] = useState(false)
  const [limitOpen, setLimitOpen] = useState(false)
  const countries = useCountries()
  const dialCode = countries.data?.find((x) => x.code === company.data?.country)?.dialCode
  const money = (v: number) => formatMoney(v, company.data?.currency ?? 'INR', i18n.resolvedLanguage)

  return (
    <section className="space-y-5">
      <BackLink />
      <PageHeader
        title={c.name}
        description={t('detail.since', { date: formatDate(c.createdAt, i18n.resolvedLanguage, company.data?.timezone) })}
        actions={
          canManage && (
            <div className="flex gap-2">
              <Button variant="outline" onClick={() => setEditing(true)}>
                <Pencil size={15} strokeWidth={1.75} aria-hidden="true" />
                {t('detail.edit')}
              </Button>
              <Button variant="ghost" onClick={() => setDeleting(true)} className="hover:text-red-600">
                <Trash2 size={15} strokeWidth={1.75} aria-hidden="true" />
                {t('detail.delete')}
              </Button>
            </div>
          )
        }
      />

      <div className="grid grid-cols-1 gap-5 lg:grid-cols-[1fr_320px]">
        <div className="space-y-5">
          <div className="rounded-xl border border-line bg-white p-5">
            <h2 className="text-[13px] font-semibold text-ink">{t('detail.contact')}</h2>
            <dl className="mt-3 grid grid-cols-1 gap-x-8 gap-y-3 sm:grid-cols-2">
              <Fact icon={Phone} label={t('fields.phone')} value={displayPhone(c.phone, dialCode)} ltr />
              <Fact icon={Phone} label={t('fields.alternatePhone')} value={displayPhone(c.alternatePhone, dialCode)} ltr />
              <Fact icon={Mail} label={t('fields.email')} value={c.email} ltr />
              <Fact label={t('fields.language')} value={c.preferredLanguage === 'ar' ? 'العربية' : c.preferredLanguage === 'en' ? 'English' : null} />
              <Fact label={t('fields.taxNumber')} value={c.taxNumber} ltr />
              {company.data?.country === 'IN' && <Fact label={t('fields.state')} value={c.stateCode} ltr />}
            </dl>
            {c.tags.length > 0 && (
              <div className="mt-4 flex flex-wrap gap-1.5">
                {c.tags.map((tag) => (
                  <span key={tag} className="rounded-md bg-brand-50 px-2 py-0.5 text-xs text-brand-700">
                    {tag}
                  </span>
                ))}
              </div>
            )}
            {c.notes && <p className="mt-4 rounded-lg bg-gray-50 px-3 py-2 text-[13px] whitespace-pre-line text-ink">{c.notes}</p>}
          </div>

          <div className="rounded-xl border border-line bg-white p-5">
            <h2 className="text-[13px] font-semibold text-ink">{t('fields.addresses')}</h2>
            {c.addresses.length === 0 ? (
              <p className="mt-2 text-xs text-muted">{t('form.noAddresses')}</p>
            ) : (
              <ul className="mt-3 grid grid-cols-1 gap-3 sm:grid-cols-2">
                {c.addresses.map((a) => (
                  <li key={a.id} className="rounded-lg border border-line p-3 text-[13px]">
                    <div className="flex items-center gap-2">
                      <MapPin size={14} strokeWidth={1.75} aria-hidden="true" className="text-muted" />
                      <span className="font-medium text-ink">{a.label ?? t('detail.address')}</span>
                      {a.isDefault && <StatusBadge tone="info" label={t('form.defaultAddress')} />}
                    </div>
                    <p className="mt-1 text-muted">{[a.line, a.city, a.postalCode].filter(Boolean).join(', ')}</p>
                  </li>
                ))}
              </ul>
            )}
          </div>

          <div className="rounded-xl border border-line bg-white p-5">
            <h2 className="flex items-center gap-2 text-[13px] font-semibold text-ink">
              <History size={15} strokeWidth={1.75} aria-hidden="true" />
              {t('detail.history')}
            </h2>
            <p className="mt-2 text-xs text-muted">{t('detail.historySoon')}</p>
          </div>
        </div>

        <aside className="h-fit rounded-xl border border-line bg-white p-5">
          <h2 className="text-[13px] font-semibold text-ink">{t('detail.credit')}</h2>
          <p className={`mt-3 text-2xl font-semibold tabular-nums ${c.balance > 0 ? 'text-red-600' : 'text-ink'}`} dir="ltr">
            {money(c.balance)}
          </p>
          <p className="text-xs text-muted">{c.balance > 0 ? t('detail.owes') : c.balance < 0 ? t('detail.advance') : t('detail.settled')}</p>
          <dl className="mt-4 space-y-2 border-t border-line pt-3 text-[13px]">
            <div className="flex justify-between">
              <dt className="text-muted">{t('detail.creditLimit')}</dt>
              <dd className="text-ink tabular-nums" dir="ltr">{c.creditLimit == null ? t('detail.noLimit') : money(c.creditLimit)}</dd>
            </div>
            {c.availableCredit != null && (
              <div className="flex justify-between">
                <dt className="text-muted">{t('detail.available')}</dt>
                <dd className="text-ink tabular-nums" dir="ltr">{money(c.availableCredit)}</dd>
              </div>
            )}
          </dl>
          {canSetLimit && (
            <Button variant="outline" size="sm" className="mt-4 w-full" onClick={() => setLimitOpen(true)}>
              {t('detail.setLimit')}
            </Button>
          )}
          <p className="mt-3 text-[11px] text-muted">{t('detail.ledgerSoon')}</p>
        </aside>
      </div>

      <CustomerFormModal customer={editing ? c : null} onClose={() => setEditing(false)} />
      <CreditLimitModal customer={limitOpen ? c : null} onClose={() => setLimitOpen(false)} />
      <ConfirmDialog
        open={deleting}
        danger
        title={t('detail.deleteTitle')}
        body={t('detail.deleteBody', { name: c.name })}
        confirmLabel={t('detail.delete')}
        busy={remove.isPending}
        onClose={() => setDeleting(false)}
        onConfirm={() =>
          remove.mutate(c.id, {
            onSuccess: () => {
              toast.success(t('detail.deleted', { name: c.name }))
              void navigate('/customers', { replace: true })
            },
            onError: (error) => {
              setDeleting(false)
              toast.error(errorMessage(t, error))
            },
          })
        }
      />
    </section>
  )
}

function Fact({ label, value, icon: Icon, ltr }: { label: string; value: string | null; icon?: typeof Phone; ltr?: boolean }) {
  return (
    <div>
      <dt className="flex items-center gap-1.5 text-[11px] text-muted">
        {Icon && <Icon size={12} strokeWidth={1.75} aria-hidden="true" />}
        {label}
      </dt>
      <dd className="mt-0.5 text-[13px] text-ink" dir={ltr && value ? 'ltr' : undefined}>
        {value ?? '—'}
      </dd>
    </div>
  )
}

function CreditLimitModal({ customer, onClose }: { customer: Customer | null; onClose: () => void }) {
  const { t } = useTranslation('customers')
  const toast = useToast()
  const update = useUpdateCreditLimit()
  const [value, setValue] = useState('')
  const [shownFor, setShownFor] = useState<string | null>(null)

  // Start from the customer's limit each time the dialog opens.
  if (customer && shownFor !== customer.id) {
    setShownFor(customer.id)
    setValue(customer.creditLimit == null ? '' : String(customer.creditLimit))
  }
  if (!customer && shownFor) setShownFor(null)

  const parsed = value.trim() === '' ? null : Number(value)
  const valid = parsed === null || (Number.isFinite(parsed) && parsed >= 0 && Math.round(parsed * 100) === parsed * 100)

  const save = (e: React.FormEvent) => {
    e.preventDefault()
    if (!customer || !valid) return
    update.mutate(
      { id: customer.id, creditLimit: parsed },
      {
        onSuccess: () => {
          toast.success(t('detail.limitSaved'))
          onClose()
        },
        onError: (error) => toast.error(errorMessage(t, error)),
      },
    )
  }

  return (
    <Modal open={!!customer} title={t('detail.setLimit')} onClose={onClose}>
      <form onSubmit={save} noValidate className="space-y-4 text-ink">
        <TextField
          label={t('detail.creditLimit')}
          type="number"
          inputMode="decimal"
          min={0}
          step="0.01"
          dir="ltr"
          value={value}
          onChange={(e) => setValue(e.target.value)}
          hint={t('detail.limitHint')}
          error={valid ? undefined : t('validation.invalidAmount', { ns: 'common' })}
          autoFocus
        />
        <div className="flex justify-end gap-3">
          <Button variant="outline" onClick={onClose} disabled={update.isPending}>
            {t('actions.cancel', { ns: 'common' })}
          </Button>
          <Button type="submit" disabled={!valid || update.isPending}>
            {update.isPending && <Spinner />}
            {t('actions.save', { ns: 'common' })}
          </Button>
        </div>
      </form>
    </Modal>
  )
}
