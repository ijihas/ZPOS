// Staff & access: list members, add staff (email invite or username/PIN login), change role and branches,
// set a POS PIN, deactivate/reactivate. The API enforces owner protections and the plan's user limit.
import { zodResolver } from '@hookform/resolvers/zod'
import { KeyRound, Lock, Pencil, Plus, UserRoundCheck, UserRoundX, UsersRound } from 'lucide-react'
import { useState } from 'react'
import { useForm, useWatch, type Control, type UseFormRegister } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import { useMe } from '@/core/auth/api'
import {
  useBranches,
  useCreateStaff,
  useRoles,
  useSetStaffActive,
  useSetStaffPin,
  useStaff,
  useSubscription,
  useUpdateStaff,
  type Branch,
  type Staff,
} from '@/core/settings/api'
import { applyServerErrors, errorMessage, fieldError } from '@/shared/forms'
import { PASSWORD_RULES } from '@/shared/password'
import { Button, Checkbox, ConfirmDialog, EmptyState, FormError, IconButton, Modal, PageHeader, SelectField, Skeleton, Spinner, StatusBadge, TextField, useToast } from '@/shared/ui'

const PIN_PATTERN = /^\d{4}$/

export default function StaffPage() {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const me = useMe()
  const staff = useStaff()
  const branches = useBranches()
  const subscription = useSubscription()
  const setActive = useSetStaffActive()
  const [creating, setCreating] = useState(false)
  const [editing, setEditing] = useState<Staff | null>(null)
  const [pinFor, setPinFor] = useState<Staff | null>(null)
  const [toggling, setToggling] = useState<Staff | null>(null)

  const limit = subscription.data?.plan.maxUsers
  const activeCount = staff.data?.filter((s) => s.isActive).length ?? 0
  const atLimit = limit != null && activeCount >= limit
  const branchName = (id: string) => branches.data?.find((b) => b.id === id)?.name

  return (
    <section>
      <PageHeader
        title={t('staff.title')}
        description={limit != null ? t('staff.usage', { used: activeCount, max: limit }) : t('staff.description')}
        actions={
          <Button onClick={() => setCreating(true)} disabled={atLimit}>
            <Plus size={16} strokeWidth={2} aria-hidden="true" />
            {t('staff.add')}
          </Button>
        }
      />
      {atLimit && <p className="mb-4 rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-xs text-amber-800">{t('staff.limitReached')}</p>}

      {staff.isSuccess && staff.data.length === 0 ? (
        <EmptyState icon={UsersRound} title={t('staff.empty')} />
      ) : (
        <div className="relative overflow-x-auto rounded-xl border border-line bg-white">
          <table className="w-full min-w-[760px] text-[13px]">
            <thead className="border-b border-line bg-gray-50/60 text-[11px] text-muted">
              <tr>
                <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('staff.person')}</th>
                <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('staff.role')}</th>
                <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('staff.branches')}</th>
                <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('staff.pin')}</th>
                <th scope="col" className="px-4 py-2.5 text-start font-medium">{t('staff.status')}</th>
                <th scope="col" className="px-4 py-2.5"><span className="sr-only">{t('actions')}</span></th>
              </tr>
            </thead>
            <tbody className="divide-y divide-line">
              {staff.isPending &&
                [0, 1, 2].map((i) => (
                  <tr key={i}>
                    <td colSpan={6} className="px-4 py-3"><Skeleton className="h-5 w-3/4" /></td>
                  </tr>
                ))}
              {staff.data?.map((s) => {
                const isMe = s.userId === me.data?.id
                return (
                  <tr key={s.membershipId} className={s.isActive ? '' : 'bg-gray-50/60'}>
                    <td className="px-4 py-3">
                      <div className="font-medium text-ink">
                        {s.fullName} {isMe && <span className="text-[11px] font-normal text-muted">({t('staff.you')})</span>}
                      </div>
                      <div className="text-[11px] text-muted" dir="ltr">{s.email ?? s.username}</div>
                    </td>
                    <td className="px-4 py-3 text-ink">{t(`roles.${s.role}`, { ns: 'dashboard', defaultValue: s.role })}</td>
                    <td className="px-4 py-3 text-muted">
                      {s.allBranches ? t('staff.allBranches') : s.branchIds.map(branchName).filter(Boolean).join(', ') || '—'}
                    </td>
                    <td className="px-4 py-3">
                      {s.pinLocked ? (
                        <span className="inline-flex items-center gap-1 text-xs text-amber-700">
                          <Lock size={12} strokeWidth={2} aria-hidden="true" />
                          {t('staff.pinLocked')}
                        </span>
                      ) : (
                        <span className="text-xs text-muted">{s.hasPin ? t('staff.pinSet') : t('staff.pinNotSet')}</span>
                      )}
                    </td>
                    <td className="px-4 py-3">
                      <StatusBadge tone={s.isActive ? 'success' : 'neutral'} label={t(s.isActive ? 'staff.active' : 'staff.inactive')} />
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex justify-end gap-1">
                        {s.isActive && (
                          <>
                            <IconButton label={t('staff.edit', { name: s.fullName })} onClick={() => setEditing(s)}>
                              <Pencil size={15} strokeWidth={1.75} />
                            </IconButton>
                            <IconButton label={t('staff.setPin', { name: s.fullName })} onClick={() => setPinFor(s)}>
                              <KeyRound size={15} strokeWidth={1.75} />
                            </IconButton>
                          </>
                        )}
                        {!isMe && (
                          <IconButton
                            label={t(s.isActive ? 'staff.deactivate' : 'staff.reactivate', { name: s.fullName })}
                            onClick={() => setToggling(s)}
                            className={s.isActive ? 'hover:text-red-600' : ''}
                          >
                            {s.isActive ? <UserRoundX size={15} strokeWidth={1.75} /> : <UserRoundCheck size={15} strokeWidth={1.75} />}
                          </IconButton>
                        )}
                      </div>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}

      <CreateStaffModal open={creating} onClose={() => setCreating(false)} branches={branches.data ?? []} />
      <EditStaffModal staff={editing} onClose={() => setEditing(null)} branches={branches.data ?? []} />
      <SetPinModal staff={pinFor} onClose={() => setPinFor(null)} />

      <ConfirmDialog
        open={!!toggling}
        danger={toggling?.isActive}
        title={t(toggling?.isActive ? 'staff.deactivateTitle' : 'staff.reactivateTitle')}
        body={t(toggling?.isActive ? 'staff.deactivateBody' : 'staff.reactivateBody', { name: toggling?.fullName })}
        confirmLabel={t(toggling?.isActive ? 'staff.deactivateConfirm' : 'staff.reactivateConfirm')}
        busy={setActive.isPending}
        onClose={() => setToggling(null)}
        onConfirm={() =>
          toggling &&
          setActive.mutate(
            { membershipId: toggling.membershipId, active: !toggling.isActive },
            {
              onSuccess: () => {
                toast.success(t(toggling.isActive ? 'staff.deactivated' : 'staff.reactivated', { name: toggling.fullName }))
                setToggling(null)
              },
              onError: (error) => toast.error(errorMessage(t, error)),
            },
          )
        }
      />
    </section>
  )
}

// ---- Shared: role select + branch access ----------------------------------------------------------

type AccessValues = { roleId: string; allBranches: boolean; branchIds: string[] }

function AccessFields<T extends AccessValues>({
  register,
  control,
  errors,
  branches,
}: {
  register: UseFormRegister<T>
  control: Control<T>
  errors: { roleId?: { message?: string; type?: string }; branchIds?: { message?: string; type?: string } }
  branches: Branch[]
}) {
  const { t } = useTranslation('settings')
  const roles = useRoles()
  // The generic form type hides these keys from react-hook-form's typing; they exist on every T.
  const reg = register as unknown as UseFormRegister<AccessValues>
  const allBranches = useWatch({ control: control as unknown as Control<AccessValues>, name: 'allBranches' })

  return (
    <>
      <SelectField label={t('staff.role')} error={fieldError(t, errors.roleId)} disabled={roles.isPending} {...reg('roleId')}>
        <option value="">{t('staff.chooseRole')}</option>
        {roles.data?.map((r) => (
          <option key={r.id} value={r.id}>
            {t(`roles.${r.name}`, { ns: 'dashboard', defaultValue: r.name })}
          </option>
        ))}
      </SelectField>
      <fieldset>
        <legend className="text-[13px] font-medium text-ink">{t('staff.branchAccess')}</legend>
        <Checkbox className="mt-2" label={t('staff.allBranches')} description={t('staff.allBranchesHint')} {...reg('allBranches')} />
        {!allBranches && (
          <div className="mt-3 grid grid-cols-1 gap-2 rounded-lg border border-line p-3 sm:grid-cols-2">
            {branches.map((b) => (
              <Checkbox key={b.id} value={b.id} label={b.name} description={b.code} {...reg('branchIds')} />
            ))}
          </div>
        )}
        {errors.branchIds && <p className="mt-1.5 text-xs text-red-600">{fieldError(t, errors.branchIds)}</p>}
      </fieldset>
    </>
  )
}

const accessSchema = {
  roleId: z.string().min(1, 'validation.chooseRole'),
  allBranches: z.boolean(),
  branchIds: z.array(z.string()),
}

const requireBranch = (v: { allBranches: boolean; branchIds: string[] }) => v.allBranches || v.branchIds.length > 0
const branchRule = { message: 'validation.chooseBranch', path: ['branchIds'] }

// ---- Create -----------------------------------------------------------------------------------------

const createSchema = z
  .object({
    fullName: z.string().trim().min(1, 'validation.required').max(200, 'validation.tooLong'),
    loginType: z.enum(['email', 'username']),
    email: z.string().trim(),
    username: z.string().trim().toLowerCase(),
    phone: z.string().trim().max(32, 'validation.tooLong'),
    password: z.string(),
    pin: z.string(),
    ...accessSchema,
  })
  .refine((v) => v.loginType !== 'email' || z.email().safeParse(v.email).success, { message: 'validation.email', path: ['email'] })
  .refine((v) => v.loginType !== 'username' || /^[a-z0-9][a-z0-9._-]{2,31}$/.test(v.username), { message: 'validation.username', path: ['username'] })
  .superRefine((v, ctx) => {
    const failed = v.password ? PASSWORD_RULES.find((r) => !r.test(v.password)) : undefined
    if (failed) ctx.addIssue({ code: 'custom', message: failed.message, path: ['password'] })
  })
  .refine((v) => !v.pin || PIN_PATTERN.test(v.pin), { message: 'validation.pin', path: ['pin'] })
  .refine((v) => v.loginType !== 'username' || !!v.password || !!v.pin, { message: 'validation.passwordOrPin', path: ['pin'] })
  .refine(requireBranch, branchRule)

const CREATE_FIELDS = ['fullName', 'email', 'username', 'phone', 'password', 'pin', 'roleId', 'branchIds'] as const

function CreateStaffModal({ open, onClose, branches }: { open: boolean; onClose: () => void; branches: Branch[] }) {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const create = useCreateStaff()
  const { register, control, handleSubmit, formState, setError, reset } = useForm({
    resolver: zodResolver(createSchema),
    defaultValues: { fullName: '', loginType: 'email' as const, email: '', username: '', phone: '', password: '', pin: '', roleId: '', allBranches: false, branchIds: [] as string[] },
  })
  const { errors } = formState
  const loginType = useWatch({ control, name: 'loginType' })

  const close = () => {
    if (create.isPending) return
    create.reset()
    reset()
    onClose()
  }

  const submit = handleSubmit((v) =>
    create.mutate(
      {
        fullName: v.fullName,
        roleId: v.roleId,
        email: v.loginType === 'email' ? v.email : undefined,
        username: v.loginType === 'username' ? v.username : undefined,
        phone: v.phone || undefined,
        password: v.password || undefined,
        pin: v.pin || undefined,
        allBranches: v.allBranches,
        branchIds: v.allBranches ? [] : v.branchIds,
      },
      {
        onSuccess: (s) => {
          toast.success(t('staff.created', { name: s.fullName }))
          close()
        },
        onError: (error) => applyServerErrors(error, setError, CREATE_FIELDS),
      },
    ),
  )

  const hasFieldErrors = Object.values(errors).some((e) => e?.type === 'server')

  return (
    <Modal
      open={open}
      size="lg"
      title={t('staff.addTitle')}
      onClose={close}
      footer={
        <>
          <Button variant="outline" onClick={close} disabled={create.isPending}>
            {t('actions.cancel', { ns: 'common' })}
          </Button>
          <Button type="submit" form="create-staff-form" disabled={create.isPending}>
            {create.isPending && <Spinner />}
            {t('staff.addSubmit')}
          </Button>
        </>
      }
    >
      <form id="create-staff-form" onSubmit={submit} noValidate className="space-y-4 text-ink">
        <FormError message={create.isError && !hasFieldErrors ? errorMessage(t, create.error) : null} />
        <TextField label={t('staff.fullName')} error={fieldError(t, errors.fullName)} {...register('fullName')} />

        <fieldset>
          <legend className="text-[13px] font-medium text-ink">{t('staff.loginType')}</legend>
          <div className="mt-2 grid grid-cols-1 gap-2 sm:grid-cols-2">
            {(['email', 'username'] as const).map((type) => (
              <label
                key={type}
                className={`flex cursor-pointer items-start gap-2.5 rounded-lg border p-3 has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-brand-500 ${
                  loginType === type ? 'border-brand-500 bg-brand-50/50' : 'border-line hover:border-gray-300'
                }`}
              >
                <input type="radio" value={type} className="mt-0.5 accent-brand-600" {...register('loginType')} />
                <span>
                  <span className="block text-[13px] font-medium">{t(`staff.loginTypes.${type}`)}</span>
                  <span className="block text-xs text-muted">{t(`staff.loginTypes.${type}Hint`)}</span>
                </span>
              </label>
            ))}
          </div>
        </fieldset>

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          {loginType === 'email' ? (
            <TextField label={t('staff.email')} type="email" dir="ltr" autoComplete="off" error={fieldError(t, errors.email)} {...register('email')} />
          ) : (
            <TextField label={t('staff.username')} dir="ltr" autoComplete="off" hint={t('staff.usernameHint')} error={fieldError(t, errors.username)} {...register('username')} />
          )}
          <TextField label={t('staff.phone')} optional={t('optional')} type="tel" dir="ltr" error={fieldError(t, errors.phone)} {...register('phone')} />
          <TextField
            label={t('staff.password')}
            optional={t('optional')}
            type="password"
            autoComplete="new-password"
            hint={loginType === 'email' ? t('staff.passwordHintEmail') : t('staff.passwordHint')}
            error={fieldError(t, errors.password)}
            {...register('password')}
          />
          <TextField
            label={t('staff.pinLabel')}
            optional={t('optional')}
            inputMode="numeric"
            maxLength={4}
            autoComplete="off"
            dir="ltr"
            hint={t('staff.pinHint')}
            error={fieldError(t, errors.pin)}
            {...register('pin')}
          />
        </div>

        <AccessFields register={register} control={control} errors={errors} branches={branches} />
      </form>
    </Modal>
  )
}

// ---- Edit role / branches ---------------------------------------------------------------------------

const editSchema = z.object(accessSchema).refine(requireBranch, branchRule)

function EditStaffModal({ staff, onClose, branches }: { staff: Staff | null; onClose: () => void; branches: Branch[] }) {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const update = useUpdateStaff()
  const { register, control, handleSubmit, formState, setError } = useForm({
    resolver: zodResolver(editSchema),
    values: { roleId: staff?.roleId ?? '', allBranches: staff?.allBranches ?? false, branchIds: staff?.branchIds ?? [] },
  })

  const close = () => {
    if (update.isPending) return
    update.reset()
    onClose()
  }

  const submit = handleSubmit((v) =>
    staff &&
    update.mutate(
      { membershipId: staff.membershipId, roleId: v.roleId, allBranches: v.allBranches, branchIds: v.allBranches ? [] : v.branchIds },
      {
        onSuccess: () => {
          toast.success(t('staff.updated', { name: staff.fullName }))
          close()
        },
        onError: (error) => applyServerErrors(error, setError, ['roleId', 'branchIds']),
      },
    ),
  )

  return (
    <Modal
      open={!!staff}
      title={t('staff.editTitle', { name: staff?.fullName })}
      onClose={close}
      footer={
        <>
          <Button variant="outline" onClick={close} disabled={update.isPending}>
            {t('actions.cancel', { ns: 'common' })}
          </Button>
          <Button type="submit" form="edit-staff-form" disabled={update.isPending}>
            {update.isPending && <Spinner />}
            {t('actions.save', { ns: 'common' })}
          </Button>
        </>
      }
    >
      <form id="edit-staff-form" onSubmit={submit} noValidate className="space-y-4 text-ink">
        <FormError message={update.isError ? errorMessage(t, update.error) : null} />
        <AccessFields register={register} control={control} errors={formState.errors} branches={branches} />
      </form>
    </Modal>
  )
}

// ---- PIN ----------------------------------------------------------------------------------------------

const pinSchema = z.object({ pin: z.string().regex(PIN_PATTERN, 'validation.pin') })

function SetPinModal({ staff, onClose }: { staff: Staff | null; onClose: () => void }) {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const setPin = useSetStaffPin()
  const { register, handleSubmit, formState, reset, setError } = useForm({ resolver: zodResolver(pinSchema), defaultValues: { pin: '' } })

  const close = () => {
    if (setPin.isPending) return
    setPin.reset()
    reset()
    onClose()
  }

  const submit = handleSubmit(({ pin }) =>
    staff &&
    setPin.mutate(
      { membershipId: staff.membershipId, pin },
      {
        onSuccess: () => {
          toast.success(t('staff.pinSaved', { name: staff.fullName }))
          close()
        },
        onError: (error) => applyServerErrors(error, setError, ['pin']),
      },
    ),
  )

  return (
    <Modal
      open={!!staff}
      title={t('staff.pinTitle', { name: staff?.fullName })}
      onClose={close}
      footer={
        <>
          <Button variant="outline" onClick={close} disabled={setPin.isPending}>
            {t('actions.cancel', { ns: 'common' })}
          </Button>
          <Button type="submit" form="set-pin-form" disabled={setPin.isPending}>
            {setPin.isPending && <Spinner />}
            {t('actions.save', { ns: 'common' })}
          </Button>
        </>
      }
    >
      <form id="set-pin-form" onSubmit={submit} noValidate className="space-y-3 text-ink">
        <p className="text-muted">{t('staff.pinBody')}</p>
        <FormError message={setPin.isError && !formState.errors.pin ? errorMessage(t, setPin.error) : null} />
        <TextField
          label={t('staff.newPin')}
          inputMode="numeric"
          maxLength={4}
          autoComplete="off"
          dir="ltr"
          className="tracking-[0.5em]"
          error={fieldError(t, formState.errors.pin)}
          {...register('pin')}
        />
      </form>
    </Modal>
  )
}
