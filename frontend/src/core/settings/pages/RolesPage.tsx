// Roles & permissions: pick a role, set its largest allowed discount (spec 5.6), tick its permissions (grouped by area),
// save. The Owner role always has everything (and 100 %) and is read-only; owner-only permissions cannot be given away.
import { Lock, ShieldCheck } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { usePermissionCatalogue, useRoles, useUpdateRolePermissions, type Role } from '@/core/settings/api'
import { useUpdateRoleDiscount } from '@/core/settings/companySettingsApi'
import { errorMessage } from '@/shared/forms'
import { Button, Checkbox, EmptyState, PageHeader, Skeleton, Spinner, useToast } from '@/shared/ui'

export default function RolesPage() {
  const { t } = useTranslation('settings')
  const roles = useRoles()
  const [selectedId, setSelectedId] = useState<string>()
  const selected = roles.data?.find((r) => r.id === selectedId) ?? roles.data?.[0]

  return (
    <section>
      <PageHeader title={t('roles.title')} description={t('roles.description')} />
      <div className="grid grid-cols-1 gap-4 lg:grid-cols-[240px_1fr]">
        <div role="listbox" aria-label={t('roles.list')} className="h-fit rounded-xl border border-line bg-white p-1.5">
          {roles.isPending && [0, 1, 2, 3].map((i) => <Skeleton key={i} className="m-1 h-9 rounded-lg" />)}
          {roles.data?.map((role) => (
            <button
              key={role.id}
              type="button"
              role="option"
              aria-selected={role.id === selected?.id}
              onClick={() => setSelectedId(role.id)}
              className={`focus-ring flex w-full items-center justify-between gap-2 rounded-lg px-3 py-2 text-start text-[13px] transition-colors ${
                role.id === selected?.id ? 'bg-brand-50 font-semibold text-brand-700' : 'text-ink hover:bg-gray-50'
              }`}
            >
              <span className="flex items-center gap-1.5">
                {role.isOwner && <Lock size={12} strokeWidth={2} aria-hidden="true" />}
                {t(`roles.${role.name}`, { ns: 'dashboard', defaultValue: role.name })}
              </span>
              <span className="text-[11px] font-normal text-muted">{t('roles.members', { count: role.memberCount })}</span>
            </button>
          ))}
        </div>

        {selected ? (
          <div className="space-y-4">
            <DiscountLimit key={`${selected.id}-${selected.maxDiscountPercent}`} role={selected} />
            <PermissionEditor key={selected.id} role={selected} />
          </div>
        ) : (
          !roles.isPending && <EmptyState icon={ShieldCheck} title={t('roles.empty')} />
        )}
      </div>
    </section>
  )
}

/** Largest line or bill discount users with this role may give, in percent (0–100). */
function DiscountLimit({ role }: { role: Role }) {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const update = useUpdateRoleDiscount()
  const [value, setValue] = useState(String(role.maxDiscountPercent))
  const parsed = Number(value)
  const valid = value.trim() !== '' && Number.isFinite(parsed) && parsed >= 0 && parsed <= 100 && Math.round(parsed * 100) === parsed * 100
  const dirty = valid && parsed !== role.maxDiscountPercent
  const name = t(`roles.${role.name}`, { ns: 'dashboard', defaultValue: role.name })

  const save = (e: React.FormEvent) => {
    e.preventDefault()
    if (!dirty) return
    update.mutate(
      { roleId: role.id, maxDiscountPercent: parsed },
      { onSuccess: () => toast.success(t('roles.discountSaved', { name })), onError: (error) => toast.error(errorMessage(t, error)) },
    )
  }

  return (
    <form onSubmit={save} className="flex flex-col gap-3 rounded-xl border border-line bg-white px-5 py-4 sm:flex-row sm:items-end sm:justify-between">
      <div>
        <label htmlFor="max-discount" className="text-[13px] font-semibold text-ink">
          {t('roles.maxDiscount')}
        </label>
        <p className="text-xs text-muted">{role.isOwner ? t('roles.maxDiscountOwner') : t('roles.maxDiscountHint')}</p>
      </div>
      <div className="flex items-start gap-2">
        <div>
          <div className="relative">
            <input
              id="max-discount"
              type="number"
              inputMode="decimal"
              min={0}
              max={100}
              step="0.5"
              dir="ltr"
              value={value}
              disabled={role.isOwner}
              onChange={(e) => setValue(e.target.value)}
              aria-invalid={!valid}
              aria-describedby={valid ? undefined : 'max-discount-error'}
              className="focus-ring h-9 w-28 rounded-lg border border-line bg-white ps-3 pe-7 text-[13px] text-ink disabled:bg-gray-50 disabled:text-muted"
            />
            <span aria-hidden="true" className="pointer-events-none absolute end-3 top-1/2 -translate-y-1/2 text-xs text-muted">
              %
            </span>
          </div>
          {!valid && (
            <p id="max-discount-error" className="mt-1 text-xs text-red-600">
              {t('validation.percent', { ns: 'common' })}
            </p>
          )}
        </div>
        {!role.isOwner && (
          <Button type="submit" variant="outline" disabled={!dirty || update.isPending}>
            {update.isPending && <Spinner />}
            {t('actions.save', { ns: 'common' })}
          </Button>
        )}
      </div>
    </form>
  )
}

function PermissionEditor({ role }: { role: Role }) {
  const { t } = useTranslation('settings')
  const toast = useToast()
  const catalogue = usePermissionCatalogue()
  const update = useUpdateRolePermissions()
  const [granted, setGranted] = useState(() => new Set(role.permissions))

  const groups = useMemo(() => {
    const map = new Map<string, NonNullable<typeof catalogue.data>>()
    for (const p of catalogue.data ?? []) map.set(p.group, [...(map.get(p.group) ?? []), p])
    return [...map.entries()]
  }, [catalogue.data])

  const dirty = granted.size !== role.permissions.length || role.permissions.some((p) => !granted.has(p))
  const readOnly = role.isOwner

  const toggle = (key: string) =>
    setGranted((current) => {
      const next = new Set(current)
      if (next.has(key)) next.delete(key)
      else next.add(key)
      return next
    })

  const save = () =>
    update.mutate(
      { roleId: role.id, permissions: [...granted] },
      {
        onSuccess: () => toast.success(t('roles.saved', { name: t(`roles.${role.name}`, { ns: 'dashboard', defaultValue: role.name }) })),
        onError: (error) => toast.error(errorMessage(t, error)),
      },
    )

  return (
    <div className="rounded-xl border border-line bg-white">
      <div className="flex flex-col gap-3 border-b border-line px-5 py-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h2 className="text-[15px] font-semibold text-ink">{t(`roles.${role.name}`, { ns: 'dashboard', defaultValue: role.name })}</h2>
          <p className="text-xs text-muted">{readOnly ? t('roles.ownerNote') : t('roles.editNote')}</p>
        </div>
        {!readOnly && (
          <div className="flex gap-2">
            <Button variant="outline" disabled={!dirty || update.isPending} onClick={() => setGranted(new Set(role.permissions))}>
              {t('actions.reset', { ns: 'common' })}
            </Button>
            <Button disabled={!dirty || update.isPending} onClick={save}>
              {update.isPending && <Spinner />}
              {t('actions.save', { ns: 'common' })}
            </Button>
          </div>
        )}
      </div>

      <div className="divide-y divide-line">
        {catalogue.isPending && <div className="space-y-2 p-5">{[0, 1, 2].map((i) => <Skeleton key={i} className="h-5 w-2/3" />)}</div>}
        {groups.map(([group, permissions]) => (
          <fieldset key={group} className="px-5 py-4">
            <legend className="sr-only">{t(`permissionGroups.${group}`, { defaultValue: group })}</legend>
            <p aria-hidden="true" className="mb-2.5 text-[11px] font-semibold tracking-wide text-muted uppercase">
              {t(`permissionGroups.${group}`, { defaultValue: group })}
            </p>
            <div className="grid grid-cols-1 gap-2.5 md:grid-cols-2">
              {permissions.map((p) => (
                <Checkbox
                  key={p.key}
                  checked={readOnly || granted.has(p.key)}
                  disabled={readOnly || p.ownerOnly}
                  onChange={() => toggle(p.key)}
                  label={t(`permissions.${p.key}`, { defaultValue: p.key })}
                  description={p.ownerOnly ? t('roles.ownerOnly') : <span dir="ltr">{p.key}</span>}
                />
              ))}
            </div>
          </fieldset>
        ))}
      </div>
    </div>
  )
}
