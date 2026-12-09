// Suppliers (spec 5.12): who the company buys from, with tax number, payment terms and what is owed to each
// (opening balance + posted purchases − returns).
import { Pencil, Plus, Search, Trash2, Truck } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { errorMessage } from '@/shared/forms'
import { Button, ConfirmDialog, EmptyState, FormError, IconButton, PageHeader, Skeleton, StatusBadge, useToast } from '@/shared/ui'
import { useDeleteSupplier, useSuppliers, type Supplier } from '../api'
import { tdClass, thClass, useFormat } from '../components/format'
import { SupplierFormModal } from '../components/SupplierDialogs'

export default function SuppliersPage() {
  const { t } = useTranslation('inventory')
  const toast = useToast()
  const f = useFormat()
  const [query, setQuery] = useState('')
  const [debounced, setDebounced] = useState('')
  const [editing, setEditing] = useState<Supplier | 'new' | null>(null)
  const [deleting, setDeleting] = useState<Supplier | null>(null)
  const suppliers = useSuppliers(debounced)
  const remove = useDeleteSupplier()

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(query.trim()), 250)
    return () => clearTimeout(timer)
  }, [query])

  const totalOwed = (suppliers.data ?? []).reduce((sum, s) => sum + s.balance, 0)

  return (
    <section>
      <PageHeader
        title={t('suppliers.title')}
        description={suppliers.data ? t('suppliers.summary', { count: suppliers.data.length, owed: f.money(totalOwed) }) : t('suppliers.description')}
        actions={
          <Button onClick={() => setEditing('new')}>
            <Plus size={16} strokeWidth={2} aria-hidden="true" />
            {t('suppliers.add')}
          </Button>
        }
      />
      <div className="relative mb-4 sm:max-w-sm">
        <Search size={16} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute start-3 top-1/2 -translate-y-1/2 text-muted" />
        <input
          type="search"
          value={query}
          onChange={(e) => setQuery(e.target.value)}
          placeholder={t('suppliers.searchPlaceholder')}
          aria-label={t('suppliers.search')}
          className="focus-ring h-9 w-full rounded-lg border border-line bg-white ps-9 pe-3 text-[13px]"
        />
      </div>

      {suppliers.isError && <FormError message={errorMessage(t, suppliers.error)} />}
      {suppliers.isSuccess && suppliers.data.length === 0 && !debounced ? (
        <EmptyState icon={Truck} title={t('suppliers.empty')} body={t('suppliers.emptyBody')} action={<Button onClick={() => setEditing('new')}>{t('suppliers.add')}</Button>} />
      ) : (
        <div className="relative overflow-x-auto rounded-xl border border-line bg-white">
          <table className="w-full min-w-[680px] text-[13px]">
            <thead className="border-b border-line bg-gray-50/60">
              <tr>
                <th scope="col" className={thClass}>{t('suppliers.name')}</th>
                <th scope="col" className={thClass}>{t('suppliers.phone')}</th>
                <th scope="col" className={thClass}>{t('suppliers.taxNumber')}</th>
                <th scope="col" className={thClass}>{t('suppliers.paymentTerms')}</th>
                <th scope="col" className={`${thClass} text-end`}>{t('suppliers.balance')}</th>
                <th scope="col" className={thClass}><span className="sr-only">{t('actions')}</span></th>
              </tr>
            </thead>
            <tbody className="divide-y divide-line">
              {suppliers.isPending &&
                [0, 1, 2].map((i) => (
                  <tr key={i}>
                    <td colSpan={6} className="px-3 py-3"><Skeleton className="h-5 w-2/3" /></td>
                  </tr>
                ))}
              {suppliers.data?.map((s) => (
                <tr key={s.id} className={s.isActive ? '' : 'opacity-60'}>
                  <td className={tdClass}>
                    <div className="flex items-center gap-2 font-medium text-ink">
                      {s.name}
                      {!s.isActive && <StatusBadge tone="neutral" label={t('suppliers.inactive')} />}
                    </div>
                    <div className="text-[11px] text-muted" dir="ltr">{s.code}</div>
                  </td>
                  <td className={`${tdClass} text-muted`} dir="ltr">{s.phone ?? '—'}</td>
                  <td className={`${tdClass} text-muted`} dir="ltr">{s.taxNumber ?? '—'}</td>
                  <td className={`${tdClass} text-muted`}>{s.paymentTermsDays === 0 ? t('suppliers.onReceipt') : t('suppliers.days', { count: s.paymentTermsDays })}</td>
                  <td className={`${tdClass} text-end tabular-nums ${s.balance > 0 ? 'font-medium text-ink' : 'text-muted'}`} dir="ltr">{f.money(s.balance)}</td>
                  <td className={tdClass}>
                    <div className="flex justify-end gap-1">
                      <IconButton label={t('suppliers.edit', { name: s.name })} onClick={() => setEditing(s)}>
                        <Pencil size={15} strokeWidth={1.75} />
                      </IconButton>
                      <IconButton label={t('suppliers.delete', { name: s.name })} onClick={() => setDeleting(s)} className="hover:text-red-600">
                        <Trash2 size={15} strokeWidth={1.75} />
                      </IconButton>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <SupplierFormModal supplier={editing} onClose={() => setEditing(null)} />
      <ConfirmDialog
        open={!!deleting}
        danger
        title={t('suppliers.deleteTitle')}
        body={t('suppliers.deleteBody', { name: deleting?.name })}
        confirmLabel={t('suppliers.deleteConfirm')}
        busy={remove.isPending}
        onClose={() => setDeleting(null)}
        onConfirm={() =>
          deleting &&
          remove.mutate(deleting.id, {
            onSuccess: () => {
              toast.success(t('suppliers.deleted', { name: deleting.name }))
              setDeleting(null)
            },
            onError: (error) => {
              setDeleting(null)
              toast.error(errorMessage(t, error))
            },
          })
        }
      />
    </section>
  )
}
