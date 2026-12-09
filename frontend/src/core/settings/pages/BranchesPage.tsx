// Branches: list with head office and status, add/edit (plan limit enforced by the API), delete, move head office.
import { zodResolver } from '@hookform/resolvers/zod'
import { MapPin, Pencil, Plus, Star, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import { useBranches, useDeleteBranch, useSaveBranch, useSetHeadOffice, useSubscription, type Branch } from '@/core/settings/api'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { Button, ConfirmDialog, EmptyState, FormError, IconButton, Modal, PageHeader, SelectField, Skeleton, Spinner, StatusBadge, TextField, useToast } from '@/shared/ui'

export default function BranchesPage() {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const branches = useBranches()
  const subscription = useSubscription()
  const remove = useDeleteBranch()
  const setHeadOffice = useSetHeadOffice()
  const [editing, setEditing] = useState<Branch | 'new' | null>(null)
  const [deleting, setDeleting] = useState<Branch | null>(null)
  const [moving, setMoving] = useState<Branch | null>(null)

  const limit = subscription.data?.plan.maxBranches
  const count = branches.data?.length ?? 0
  const atLimit = limit != null && count >= limit

  return (
    <section>
      <PageHeader
        title={t('branches.title')}
        description={limit != null ? t('branches.usage', { used: count, max: limit }) : t('branches.description')}
        actions={
          <Button onClick={() => setEditing('new')} disabled={atLimit} title={atLimit ? t('branches.limitReached') : undefined}>
            <Plus size={16} strokeWidth={2} aria-hidden="true" />
            {t('branches.add')}
          </Button>
        }
      />
      {atLimit && <p className="mb-4 rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-xs text-amber-800">{t('branches.limitReached')}</p>}

      {branches.isSuccess && branches.data.length === 0 ? (
        <EmptyState icon={MapPin} title={t('branches.empty')} />
      ) : (
        <div className="relative overflow-x-auto rounded-xl border border-line bg-white">
          <table className="w-full min-w-[640px] text-start text-[13px]">
            <thead className="border-b border-line bg-gray-50/60 text-[11px] text-muted">
              <tr>
                <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('branches.name')}</th>
                <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('branches.contact')}</th>
                <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('branches.status')}</th>
                <th scope="col" className="px-4 py-2.5 text-end font-medium"><span className="sr-only">{t('actions')}</span></th>
              </tr>
            </thead>
            <tbody className="divide-y divide-line">
              {branches.isPending &&
                [0, 1].map((i) => (
                  <tr key={i}>
                    <td colSpan={4} className="px-4 py-3"><Skeleton className="h-5 w-2/3" /></td>
                  </tr>
                ))}
              {branches.data?.map((b) => (
                <tr key={b.id}>
                  <td className="px-4 py-3">
                    <div className="flex items-center gap-2">
                      <span className="font-medium text-ink">{b.name}</span>
                      {b.isHeadOffice && <StatusBadge tone="info" label={t('branches.headOffice')} />}
                    </div>
                    <span className="text-[11px] text-muted" dir="ltr">{b.code}</span>
                  </td>
                  <td className="px-4 py-3 text-muted">
                    <div>{b.address ?? '—'}</div>
                    {b.phone && <div className="text-[11px]" dir="ltr">{b.phone}</div>}
                  </td>
                  <td className="px-4 py-3">
                    <StatusBadge tone={b.status === 'Active' ? 'success' : 'neutral'} label={t(`branchStatus.${b.status}`)} />
                  </td>
                  <td className="px-4 py-3">
                    <div className="flex justify-end gap-1">
                      {!b.isHeadOffice && b.status === 'Active' && (
                        <IconButton label={t('branches.makeHeadOffice', { name: b.name })} onClick={() => setMoving(b)}>
                          <Star size={15} strokeWidth={1.75} />
                        </IconButton>
                      )}
                      <IconButton label={t('branches.edit', { name: b.name })} onClick={() => setEditing(b)}>
                        <Pencil size={15} strokeWidth={1.75} />
                      </IconButton>
                      {!b.isHeadOffice && (
                        <IconButton label={t('branches.delete', { name: b.name })} onClick={() => setDeleting(b)} className="hover:text-red-600">
                          <Trash2 size={15} strokeWidth={1.75} />
                        </IconButton>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <BranchFormModal branch={editing} onClose={() => setEditing(null)} />

      <ConfirmDialog
        open={!!deleting}
        danger
        title={t('branches.deleteTitle')}
        body={t('branches.deleteBody', { name: deleting?.name })}
        confirmLabel={t('branches.deleteConfirm')}
        busy={remove.isPending}
        onClose={() => setDeleting(null)}
        onConfirm={() =>
          deleting &&
          remove.mutate(deleting.id, {
            onSuccess: () => {
              toast.success(t('branches.deleted', { name: deleting.name }))
              setDeleting(null)
            },
            onError: (error) => toast.error(errorMessage(t, error)),
          })
        }
      />

      <ConfirmDialog
        open={!!moving}
        title={t('branches.moveTitle')}
        body={t('branches.moveBody', { name: moving?.name })}
        confirmLabel={t('branches.moveConfirm')}
        busy={setHeadOffice.isPending}
        onClose={() => setMoving(null)}
        onConfirm={() =>
          moving &&
          setHeadOffice.mutate(moving.id, {
            onSuccess: () => {
              toast.success(t('branches.moved', { name: moving.name }))
              setMoving(null)
            },
            onError: (error) => toast.error(errorMessage(t, error)),
          })
        }
      />
    </section>
  )
}

const schema = z.object({
  name: z.string().trim().min(1, 'validation.required').max(200, 'validation.tooLong'),
  code: z.string().trim().max(16, 'validation.tooLong'),
  address: z.string().trim().max(500, 'validation.tooLong'),
  phone: z.string().trim().max(32, 'validation.tooLong'),
  status: z.enum(['Active', 'Inactive']),
})

const FIELDS = ['name', 'code', 'address', 'phone', 'status'] as const

function BranchFormModal({ branch, onClose }: { branch: Branch | 'new' | null; onClose: () => void }) {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const save = useSaveBranch()
  const existing = branch && branch !== 'new' ? branch : null

  const { register, handleSubmit, formState, setError, reset } = useForm({
    resolver: zodResolver(schema),
    values: {
      name: existing?.name ?? '',
      code: existing?.code ?? '',
      address: existing?.address ?? '',
      phone: existing?.phone ?? '',
      status: existing?.status ?? 'Active',
    },
  })
  const { errors } = formState

  const close = () => {
    if (save.isPending) return
    save.reset()
    reset()
    onClose()
  }

  const submit = handleSubmit((values) =>
    save.mutate(
      {
        id: existing?.id,
        name: values.name,
        code: values.code || undefined,
        address: values.address || undefined,
        phone: values.phone || undefined,
        status: values.status,
      },
      {
        onSuccess: (saved) => {
          toast.success(t(existing ? 'branches.updated' : 'branches.created', { name: saved.name }))
          close()
        },
        onError: (error) => applyServerErrors(error, setError, FIELDS),
      },
    ),
  )

  const hasFieldErrors = Object.values(errors).some((e) => e?.type === 'server')

  return (
    <Modal
      open={!!branch}
      title={existing ? t('branches.editTitle') : t('branches.addTitle')}
      onClose={close}
      footer={
        <>
          <Button variant="outline" onClick={close} disabled={save.isPending}>
            {t('actions.cancel', { ns: 'common' })}
          </Button>
          <Button type="submit" form="branch-form" disabled={save.isPending}>
            {save.isPending && <Spinner />}
            {t('actions.save', { ns: 'common' })}
          </Button>
        </>
      }
    >
      <form id="branch-form" onSubmit={submit} noValidate className="space-y-4 text-ink">
        <FormError message={save.isError && !hasFieldErrors ? errorMessage(t, save.error) : null} />
        <TextField label={t('branches.name')} error={fieldError(t, errors.name)} {...register('name')} />
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <TextField label={t('branches.code')} optional={t('optional')} hint={existing ? undefined : t('branches.codeHint')} dir="ltr" error={fieldError(t, errors.code)} {...register('code')} />
          <TextField label={t('branches.phone')} optional={t('optional')} type="tel" dir="ltr" error={fieldError(t, errors.phone)} {...register('phone')} />
        </div>
        <TextField label={t('branches.address')} optional={t('optional')} error={fieldError(t, errors.address)} {...register('address')} />
        {existing && !existing.isHeadOffice && (
          <SelectField label={t('branches.status')} error={fieldError(t, errors.status)} {...register('status')}>
            <option value="Active">{t('branchStatus.Active')}</option>
            <option value="Inactive">{t('branchStatus.Inactive')}</option>
          </SelectField>
        )}
      </form>
    </Modal>
  )
}
