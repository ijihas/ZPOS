// Company and branch switchers for the top bar. Switching asks the API for a token scoped to the new
// company/branch (select-company); all cached data is dropped so nothing from the old scope shows.
import { useQueryClient } from '@tanstack/react-query'
import { Building2, Check, ChevronDown, MapPin, type LucideIcon } from 'lucide-react'
import { useEffect, useId, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { selectCompany } from '@/core/auth/api'
import { useMyCompanies } from '@/core/dashboard/hooks/useDashboard'
import { useBranches } from '@/core/settings/api'
import { useSession } from '@/shared/api/session'
import { errorMessage } from '@/shared/forms'
import { useToast } from '@/shared/ui'

type Option = { id: string; label: string; hint?: string; disabled?: boolean }

type MenuProps = {
  icon: LucideIcon
  label: string
  value?: string
  options: Option[]
  onChoose: (id: string) => void
  busy?: boolean
  className?: string
}

function SwitcherMenu({ icon: Icon, label, value, options, onChoose, busy, className = '' }: MenuProps) {
  const [open, setOpen] = useState(false)
  const rootRef = useRef<HTMLDivElement>(null)
  const listRef = useRef<HTMLUListElement>(null)
  const listId = useId()
  const current = options.find((o) => o.id === value)

  useEffect(() => {
    if (!open) return
    listRef.current?.querySelector<HTMLElement>('[aria-selected="true"], [role="option"]')?.focus()
    const onPointer = (e: PointerEvent) => !rootRef.current?.contains(e.target as Node) && setOpen(false)
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && setOpen(false)
    document.addEventListener('pointerdown', onPointer)
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('pointerdown', onPointer)
      document.removeEventListener('keydown', onKey)
    }
  }, [open])

  const onListKeyDown = (e: React.KeyboardEvent) => {
    if (e.key !== 'ArrowDown' && e.key !== 'ArrowUp') return
    e.preventDefault()
    const items = [...(listRef.current?.querySelectorAll<HTMLElement>('[role="option"]:not([aria-disabled="true"])') ?? [])]
    const index = items.indexOf(document.activeElement as HTMLElement)
    items[(index + (e.key === 'ArrowDown' ? 1 : -1) + items.length) % items.length]?.focus()
  }

  const choose = (option: Option) => {
    setOpen(false)
    if (!option.disabled && option.id !== value) onChoose(option.id)
  }

  return (
    <div ref={rootRef} className={`relative flex min-w-0 ${className}`}>
      <button
        type="button"
        aria-haspopup="listbox"
        aria-expanded={open}
        aria-controls={listId}
        aria-label={`${label}: ${current?.label ?? ''}`}
        disabled={busy || options.length === 0}
        onClick={() => setOpen((v) => !v)}
        className="focus-ring flex h-8 max-w-56 min-w-0 items-center gap-1.5 rounded-lg border border-line bg-white px-2.5 text-[13px] text-ink transition-colors hover:bg-gray-50 disabled:opacity-60"
      >
        <Icon size={14} strokeWidth={1.75} aria-hidden="true" className="shrink-0 text-muted" />
        <span dir="auto" className="truncate font-medium">{current?.label ?? '…'}</span>
        <ChevronDown size={14} strokeWidth={1.75} aria-hidden="true" className={`shrink-0 text-muted transition-transform ${open ? 'rotate-180' : ''}`} />
      </button>

      {open && (
        <ul
          ref={listRef}
          id={listId}
          role="listbox"
          aria-label={label}
          onKeyDown={onListKeyDown}
          className="absolute start-0 top-full z-40 mt-1 max-h-72 w-64 overflow-auto rounded-lg border border-line bg-white py-1 shadow-lg"
        >
          {options.map((option) => (
            <li
              key={option.id}
              role="option"
              tabIndex={-1}
              aria-selected={option.id === value}
              aria-disabled={option.disabled || undefined}
              onClick={() => choose(option)}
              onKeyDown={(e) => {
                if (e.key === 'Enter' || e.key === ' ') {
                  e.preventDefault()
                  choose(option)
                }
              }}
              className={`flex items-center gap-2 px-3 py-2 text-[13px] outline-none focus-visible:bg-gray-100 ${
                option.disabled ? 'cursor-not-allowed text-muted' : 'cursor-pointer hover:bg-gray-50'
              }`}
            >
              <span className="min-w-0 flex-1">
                <span className="block truncate font-medium">{option.label}</span>
                {option.hint && <span className="block text-[11px] text-muted">{option.hint}</span>}
              </span>
              {option.id === value && <Check size={14} strokeWidth={2} aria-hidden="true" className="shrink-0 text-brand-600" />}
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

function useSwitch() {
  const { t } = useTranslation()
  const toast = useToast()
  const queryClient = useQueryClient()
  const [busy, setBusy] = useState(false)

  const run = async (companyId: string, branchId?: string) => {
    setBusy(true)
    try {
      await selectCompany(queryClient, companyId, branchId)
      return true
    } catch (error) {
      toast.error(errorMessage(t, error))
      return false
    } finally {
      setBusy(false)
    }
  }
  return { busy, run }
}

export function CompanySwitcher() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const session = useSession()
  const companies = useMyCompanies()
  const { busy, run } = useSwitch()

  const options: Option[] = (companies.data ?? []).map((c) => ({
    id: c.id,
    label: c.name,
    hint: c.status === 'Active' ? c.code : `${c.code} · ${t('status.Suspended')}`,
    disabled: c.status !== 'Active',
  }))

  return (
    <SwitcherMenu
      icon={Building2}
      label={t('shell.company')}
      value={session?.companyId ?? undefined}
      options={options}
      busy={busy}
      // Another company has other apps: start again from its launcher view.
      onChoose={async (id) => (await run(id)) && navigate('/')}
    />
  )
}

export function BranchSwitcher() {
  const { t } = useTranslation()
  const session = useSession()
  const branches = useBranches()
  const { busy, run } = useSwitch()

  const options: Option[] = (branches.data ?? []).map((b) => ({
    id: b.id,
    label: b.name,
    hint: b.isHeadOffice ? `${b.code} · ${t('shell.headOffice')}` : b.code,
    disabled: b.status !== 'Active',
  }))

  if (!session?.companyId) return null
  return (
    <SwitcherMenu
      icon={MapPin}
      label={t('shell.branch')}
      value={session.branchId ?? undefined}
      options={options}
      busy={busy}
      className="hidden sm:flex"
      onChoose={(id) => void run(session.companyId!, id)}
    />
  )
}
