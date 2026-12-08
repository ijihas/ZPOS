// Payment methods (spec 5.5): the methods offered at checkout, in order. Switch them on or off, rename, ask for a
// reference number (card / UPI / transfer), add wallets or others. Cash and Credit (on account) are built in.
import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowDown, ArrowUp, Banknote, CreditCard, Landmark, NotebookPen, Pencil, Plus, Smartphone, Trash2, Wallet, type LucideIcon } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import {
  useDeletePaymentMethod,
  usePaymentMethods,
  useSavePaymentMethod,
  type PaymentMethod,
  type PaymentMethodKind,
} from '@/core/settings/companySettingsApi'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { Button, Checkbox, ConfirmDialog, FormError, IconButton, Modal, PageHeader, SelectField, Skeleton, Spinner, StatusBadge, TextField, useToast } from '@/shared/ui'

const ICONS: Record<PaymentMethodKind, LucideIcon> = {
  Cash: Banknote,
  Card: CreditCard,
  Upi: Smartphone,
  BankTransfer: Landmark,
  Wallet: Wallet,
  Credit: NotebookPen,
  Other: Wallet,
}

/** Kinds a company can add (Cash and Credit exist once, built in). */
const ADDABLE: PaymentMethodKind[] = ['Card', 'Upi', 'BankTransfer', 'Wallet', 'Other']

export default function PaymentMethodsPage() {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const methods = usePaymentMethods()
  const save = useSavePaymentMethod()
  const remove = useDeletePaymentMethod()
  const [editing, setEditing] = useState<PaymentMethod | 'new' | null>(null)
  const [deleting, setDeleting] = useState<PaymentMethod | null>(null)
  const list = methods.data ?? []

  const update = (m: PaymentMethod, change: Partial<PaymentMethod>, message?: string) =>
    save.mutate(
      { id: m.id, kind: m.kind, name: m.name, isActive: m.isActive, asksForReference: m.asksForReference, sortOrder: m.sortOrder, ...change },
      { onSuccess: () => message && toast.success(message), onError: (error) => toast.error(errorMessage(t, error)) },
    )

  /** Swaps the sort order with the neighbour (renumbering 0..n so equal orders do not get stuck). */
  const move = (index: number, by: -1 | 1) => {
    const other = list[index + by]
    if (!other) return
    update(list[index], { sortOrder: index + by })
    update(other, { sortOrder: index })
  }

  return (
    <section>
      <PageHeader
        title={t('payments.title')}
        description={t('payments.description')}
        actions={
          <Button onClick={() => setEditing('new')}>
            <Plus size={16} strokeWidth={2} aria-hidden="true" />
            {t('payments.add')}
          </Button>
        }
      />

      <ul className="divide-y divide-line rounded-xl border border-line bg-white">
        {methods.isPending &&
          [0, 1, 2].map((i) => (
            <li key={i} className="px-4 py-3">
              <Skeleton className="h-5 w-1/2" />
            </li>
          ))}
        {list.map((m, index) => {
          const Icon = ICONS[m.kind]
          return (
            <li key={m.id} className="flex flex-col gap-3 px-4 py-3 sm:flex-row sm:items-center">
              <div className="flex min-w-0 flex-1 items-center gap-3">
                <span aria-hidden="true" className={`flex size-9 shrink-0 items-center justify-center rounded-lg ${m.isActive ? 'bg-brand-50 text-brand-600' : 'bg-gray-100 text-muted'}`}>
                  <Icon size={17} strokeWidth={1.75} />
                </span>
                <div className="min-w-0">
                  <p className={`text-[13px] font-medium ${m.isActive ? 'text-ink' : 'text-muted'}`}>
                    {m.name}
                    {m.isBuiltIn && <span className="ms-2 text-[11px] font-normal text-muted">{t('payments.builtIn')}</span>}
                  </p>
                  <p className="text-xs text-muted">
                    {t(`payments.kinds.${m.kind}`)}
                    {m.asksForReference && ` · ${t('payments.asksReference')}`}
                  </p>
                </div>
              </div>
              <div className="flex items-center gap-1 sm:justify-end">
                <StatusBadge tone={m.isActive ? 'success' : 'neutral'} label={m.isActive ? t('payments.on') : t('payments.off')} />
                <Button
                  size="sm"
                  variant="ghost"
                  disabled={save.isPending}
                  onClick={() => update(m, { isActive: !m.isActive }, t(m.isActive ? 'payments.switchedOff' : 'payments.switchedOn', { name: m.name }))}
                >
                  {m.isActive ? t('payments.switchOff') : t('payments.switchOn')}
                </Button>
                <IconButton label={t('payments.moveUp', { name: m.name })} disabled={index === 0 || save.isPending} onClick={() => move(index, -1)}>
                  <ArrowUp size={15} strokeWidth={1.75} />
                </IconButton>
                <IconButton label={t('payments.moveDown', { name: m.name })} disabled={index === list.length - 1 || save.isPending} onClick={() => move(index, 1)}>
                  <ArrowDown size={15} strokeWidth={1.75} />
                </IconButton>
                <IconButton label={t('payments.edit', { name: m.name })} onClick={() => setEditing(m)}>
                  <Pencil size={15} strokeWidth={1.75} />
                </IconButton>
                {!m.isBuiltIn && (
                  <IconButton label={t('payments.delete', { name: m.name })} onClick={() => setDeleting(m)} className="hover:text-red-600">
                    <Trash2 size={15} strokeWidth={1.75} />
                  </IconButton>
                )}
              </div>
            </li>
          )
        })}
      </ul>
      {methods.isError && <FormError message={errorMessage(t, methods.error)} />}

      <MethodModal method={editing} onClose={() => setEditing(null)} />
      <ConfirmDialog
        open={!!deleting}
        danger
        title={t('payments.deleteTitle')}
        body={t('payments.deleteBody', { name: deleting?.name })}
        confirmLabel={t('payments.deleteConfirm')}
        busy={remove.isPending}
        onClose={() => setDeleting(null)}
        onConfirm={() =>
          deleting &&
          remove.mutate(deleting.id, {
            onSuccess: () => {
              toast.success(t('payments.deleted', { name: deleting.name }))
              setDeleting(null)
            },
            onError: (error) => toast.error(errorMessage(t, error)),
          })
        }
      />
    </section>
  )
}

const schema = z.object({
  kind: z.enum(['Cash', 'Card', 'Upi', 'BankTransfer', 'Wallet', 'Credit', 'Other']),
  name: z.string().trim().min(1, 'validation.required').max(64, 'validation.tooLong'),
  asksForReference: z.boolean(),
})

function MethodModal({ method, onClose }: { method: PaymentMethod | 'new' | null; onClose: () => void }) {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const save = useSavePaymentMethod()
  const existing = method && method !== 'new' ? method : null

  const { register, handleSubmit, formState, setError, reset } = useForm({
    resolver: zodResolver(schema),
    values: { kind: existing?.kind ?? 'Wallet', name: existing?.name ?? '', asksForReference: existing?.asksForReference ?? false },
  })
  const { errors } = formState

  const close = () => {
    if (save.isPending) return
    save.reset()
    reset()
    onClose()
  }

  const submit = handleSubmit((v) =>
    save.mutate(
      { id: existing?.id, kind: v.kind, name: v.name, asksForReference: v.asksForReference, isActive: existing?.isActive ?? true, sortOrder: existing?.sortOrder },
      {
        onSuccess: (saved) => {
          toast.success(t(existing ? 'payments.updated' : 'payments.created', { name: saved.name }))
          close()
        },
        onError: (error) => applyServerErrors(error, setError, ['kind', 'name']),
      },
    ),
  )

  const hasFieldErrors = Object.values(errors).some((e) => e?.type === 'server')

  return (
    <Modal
      open={!!method}
      title={existing ? t('payments.editTitle') : t('payments.addTitle')}
      onClose={close}
      footer={
        <>
          <Button variant="outline" onClick={close} disabled={save.isPending}>
            {t('actions.cancel', { ns: 'common' })}
          </Button>
          <Button type="submit" form="payment-method-form" disabled={save.isPending}>
            {save.isPending && <Spinner />}
            {t('actions.save', { ns: 'common' })}
          </Button>
        </>
      }
    >
      <form id="payment-method-form" onSubmit={submit} noValidate className="space-y-4 text-ink">
        <FormError message={save.isError && !hasFieldErrors ? errorMessage(t, save.error) : null} />
        <TextField label={t('payments.name')} error={fieldError(t, errors.name)} {...register('name')} />
        {existing?.isBuiltIn ? (
          <p className="text-xs text-muted">{t('payments.builtInKind', { kind: t(`payments.kinds.${existing.kind}`) })}</p>
        ) : (
          <SelectField label={t('payments.kind')} error={fieldError(t, errors.kind)} {...register('kind')}>
            {ADDABLE.map((k) => (
              <option key={k} value={k}>
                {t(`payments.kinds.${k}`)}
              </option>
            ))}
          </SelectField>
        )}
        <Checkbox label={t('payments.asksReference')} description={t('payments.asksReferenceHint')} {...register('asksForReference')} />
      </form>
    </Modal>
  )
}
