// Customers (spec 5.4): search by phone or name (as you type), filter by tag, page through, add a customer, open one.
// A search for a number nobody has offers to add a customer with it.
import { ChevronLeft, ChevronRight, Plus, Search, UserRound, Users } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { useCountries } from '@/core/companies/api'
import { useCurrentCompany } from '@/core/dashboard/hooks/useDashboard'
import { usePermission } from '@/shared/api/session'
import { errorMessage } from '@/shared/forms'
import { Button, EmptyState, FormError, IconButton, PageHeader, Skeleton } from '@/shared/ui'
import { formatMoney } from '@/shared/utils/format'
import { CUSTOMER_PAGE_SIZE, displayPhone, useCustomers, useCustomerTags } from './api'
import { CustomerFormModal } from './CustomerFormModal'

const looksLikePhone = (value: string) => /^\+?[\d\s\-()]{6,}$/.test(value.trim())

export default function CustomersPage() {
  const { t, i18n } = useTranslation('customers')
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const company = useCurrentCompany()
  const canManage = usePermission('customers.manage')
  const search = params.get('q') ?? ''
  const tag = params.get('tag') ?? ''
  const page = Math.max(1, Number(params.get('page') ?? 1))
  const [draft, setDraft] = useState(search)
  const [adding, setAdding] = useState(false)
  const customers = useCustomers(search, tag, page)
  const tags = useCustomerTags()

  // Search as you type, 250 ms after the last key.
  useEffect(() => {
    if (draft.trim() === search) return
    const timer = setTimeout(() => update({ q: draft.trim(), page: '' }), 250)
    return () => clearTimeout(timer)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [draft])

  function update(next: Record<string, string>) {
    setParams(
      (current) => {
        const merged = new URLSearchParams(current)
        for (const [key, value] of Object.entries(next)) {
          if (value) merged.set(key, value)
          else merged.delete(key)
        }
        return merged
      },
      { replace: true },
    )
  }

  const data = customers.data
  const pages = data ? Math.max(1, Math.ceil(data.total / CUSTOMER_PAGE_SIZE)) : 1
  const currency = company.data?.currency ?? 'INR'
  const dialCode = useCountries().data?.find((x) => x.code === company.data?.country)?.dialCode
  const money = (v: number) => formatMoney(v, currency, i18n.resolvedLanguage)
  const noResults = customers.isSuccess && data?.total === 0

  return (
    <section>
      <PageHeader
        title={t('title')}
        description={data ? t('count', { count: data.total }) : t('description')}
        actions={
          canManage && (
            <Button onClick={() => setAdding(true)}>
              <Plus size={16} strokeWidth={2} aria-hidden="true" />
              {t('add')}
            </Button>
          )
        }
      />

      <div className="mb-4 flex flex-col gap-3 sm:flex-row sm:items-center">
        <div className="relative flex-1 sm:max-w-sm">
          <Search size={16} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute start-3 top-1/2 -translate-y-1/2 text-muted" />
          <input
            type="search"
            value={draft}
            onChange={(e) => setDraft(e.target.value)}
            placeholder={t('searchPlaceholder')}
            aria-label={t('searchLabel')}
            autoFocus
            className="focus-ring h-9 w-full rounded-lg border border-line bg-white ps-9 pe-3 text-[13px] text-ink placeholder:text-muted"
          />
        </div>
        {!!tags.data?.length && (
          <div className="flex flex-wrap gap-1.5" role="group" aria-label={t('tagFilter')}>
            {tags.data.map((tg) => (
              <button
                key={tg}
                type="button"
                aria-pressed={tag === tg}
                onClick={() => update({ tag: tag === tg ? '' : tg, page: '' })}
                className={`focus-ring h-7 rounded-full border px-2.5 text-xs transition-colors ${
                  tag === tg ? 'border-brand-500 bg-brand-50 text-brand-700' : 'border-line bg-white text-muted hover:text-ink'
                }`}
              >
                {tg}
              </button>
            ))}
          </div>
        )}
      </div>

      {customers.isError && <FormError message={errorMessage(t, customers.error)} />}

      {noResults && !search && !tag ? (
        <EmptyState
          icon={Users}
          title={t('empty')}
          body={t('emptyBody')}
          action={canManage && <Button onClick={() => setAdding(true)}>{t('add')}</Button>}
        />
      ) : noResults ? (
        <EmptyState
          icon={Search}
          title={t('noMatches', { query: search || tag })}
          action={
            canManage &&
            looksLikePhone(search) && (
              <Button onClick={() => setAdding(true)}>
                <Plus size={16} strokeWidth={2} aria-hidden="true" />
                {t('addWithPhone', { phone: search })}
              </Button>
            )
          }
        />
      ) : (
        <div className="overflow-hidden rounded-xl border border-line bg-white">
          {/* Phones: one tappable card per customer. */}
          <ul className="divide-y divide-line sm:hidden">
            {customers.isPending &&
              [0, 1, 2].map((i) => (
                <li key={i} className="px-4 py-3">
                  <Skeleton className="h-10 w-full" />
                </li>
              ))}
            {data?.items.map((c) => (
              <li key={c.id}>
                <Link to={`/customers/${c.id}`} className="focus-ring flex min-h-14 items-center justify-between gap-3 px-4 py-3">
                  <span className="min-w-0">
                    <span className="block truncate text-[13px] font-medium text-ink">{c.name}</span>
                    <span className="block text-xs text-muted" dir="ltr">
                      {displayPhone(c.phone, dialCode)}
                    </span>
                  </span>
                  {c.balance !== 0 && (
                    <span className={`shrink-0 text-xs tabular-nums ${c.balance > 0 ? 'font-medium text-red-600' : 'text-muted'}`} dir="ltr">
                      {money(c.balance)}
                    </span>
                  )}
                </Link>
              </li>
            ))}
          </ul>
          <table className="hidden w-full text-[13px] sm:table">
            <thead className="border-b border-line bg-gray-50/60 text-[11px] text-muted">
              <tr>
                <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('fields.name')}</th>
                <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('fields.phone')}</th>
                <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('fields.tags')}</th>
                <th scope="col" className="px-4 py-2.5 text-end font-medium">{t('fields.balance')}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-line">
              {customers.isPending &&
                [0, 1, 2, 3].map((i) => (
                  <tr key={i}>
                    <td colSpan={4} className="px-4 py-3"><Skeleton className="h-5 w-2/3" /></td>
                  </tr>
                ))}
              {data?.items.map((c) => (
                <tr key={c.id} className="cursor-pointer hover:bg-gray-50/70" onClick={() => navigate(`/customers/${c.id}`)}>
                  <td className="px-4 py-3">
                    <Link to={`/customers/${c.id}`} className="focus-ring flex items-center gap-2 rounded font-medium text-ink" onClick={(e) => e.stopPropagation()}>
                      <UserRound size={15} strokeWidth={1.75} aria-hidden="true" className="text-muted" />
                      {c.name}
                    </Link>
                    {c.email && <span className="ms-6 block text-[11px] text-muted" dir="ltr">{c.email}</span>}
                  </td>
                  <td className="px-4 py-3 text-ink" dir="ltr">{displayPhone(c.phone, dialCode)}</td>
                  <td className="px-4 py-3">
                    <div className="flex flex-wrap gap-1">
                      {c.tags.map((tg) => (
                        <span key={tg} className="rounded-md bg-gray-100 px-1.5 py-0.5 text-[11px] text-muted">{tg}</span>
                      ))}
                    </div>
                  </td>
                  <td className={`px-4 py-3 text-end tabular-nums ${c.balance > 0 ? 'font-medium text-red-600' : 'text-muted'}`} dir="ltr">
                    {c.balance === 0 ? '—' : money(c.balance)}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          {data && pages > 1 && (
            <nav aria-label={t('pagination')} className="flex items-center justify-between border-t border-line px-4 py-2 text-xs text-muted">
              <span>{t('pageOf', { page, pages })}</span>
              <span className="flex gap-1">
                <IconButton label={t('previous')} disabled={page <= 1} onClick={() => update({ page: String(page - 1) })}>
                  <ChevronLeft size={16} className="rtl:-scale-x-100" />
                </IconButton>
                <IconButton label={t('next')} disabled={page >= pages} onClick={() => update({ page: String(page + 1) })}>
                  <ChevronRight size={16} className="rtl:-scale-x-100" />
                </IconButton>
              </span>
            </nav>
          )}
        </div>
      )}

      <CustomerFormModal
        customer={adding ? 'new' : null}
        initialPhone={looksLikePhone(search) ? search : undefined}
        onClose={() => setAdding(false)}
        onSaved={(c) => navigate(`/customers/${c.id}`)}
      />
    </section>
  )
}
