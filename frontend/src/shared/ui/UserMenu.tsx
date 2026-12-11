// Avatar + name + chevron opening a small menu (Profile, Settings, Sign out); Escape/outside click closes.
// Sign out ends the session unless the caller handles the items itself (onSelect).
import { ChevronDown, LogOut, Settings, User } from 'lucide-react'
import { useContext, useEffect, useId, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { AuthContext } from '@/app/auth'

type Props = { name: string; onSelect?: (item: 'profile' | 'settings' | 'signOut') => void }

const initials = (name: string) =>
  name
    .split(/\s+/)
    .map((p) => p[0])
    .slice(0, 2)
    .join('')
    .toUpperCase()

export function UserMenu({ name, onSelect }: Props) {
  const { t } = useTranslation()
  // Without an onSelect, Settings opens the settings page and Sign out ends the session.
  const auth = useContext(AuthContext)
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const rootRef = useRef<HTMLDivElement>(null)
  const menuRef = useRef<HTMLDivElement>(null)
  const menuId = useId()

  useEffect(() => {
    if (!open) return
    menuRef.current?.querySelector<HTMLElement>('[role="menuitem"]')?.focus()
    const onPointer = (e: PointerEvent) => !rootRef.current?.contains(e.target as Node) && setOpen(false)
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && setOpen(false)
    document.addEventListener('pointerdown', onPointer)
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('pointerdown', onPointer)
      document.removeEventListener('keydown', onKey)
    }
  }, [open])

  // Arrow keys move between items, as in a native menu.
  const onMenuKeyDown = (e: React.KeyboardEvent) => {
    if (e.key !== 'ArrowDown' && e.key !== 'ArrowUp') return
    e.preventDefault()
    const items = [...(menuRef.current?.querySelectorAll<HTMLElement>('[role="menuitem"]') ?? [])]
    const index = items.indexOf(document.activeElement as HTMLElement)
    items[(index + (e.key === 'ArrowDown' ? 1 : -1) + items.length) % items.length]?.focus()
  }

  const items = [
    { id: 'profile', label: t('topBar.profile'), Icon: User },
    { id: 'settings', label: t('topBar.settings'), Icon: Settings },
    { id: 'signOut', label: t('topBar.signOut'), Icon: LogOut },
  ] as const

  return (
    <div ref={rootRef} className="relative">
      <button
        type="button"
        aria-haspopup="menu"
        aria-expanded={open}
        aria-controls={menuId}
        aria-label={`${t('topBar.userMenu')}: ${name}`}
        onClick={() => setOpen((v) => !v)}
        className="focus-ring flex items-center gap-2 rounded-lg py-1 ps-1 pe-2 transition-colors hover:bg-gray-100"
      >
        <span aria-hidden="true" className="flex size-8 items-center justify-center rounded-full bg-brand-100 text-[11px] font-semibold text-brand-700">
          {initials(name)}
        </span>
        <span className="hidden text-[13px] font-medium text-ink md:inline">{name}</span>
        <ChevronDown size={14} strokeWidth={1.75} className={`text-muted transition-transform ${open ? 'rotate-180' : ''}`} />
      </button>

      {open && (
        <div
          ref={menuRef}
          id={menuId}
          role="menu"
          onKeyDown={onMenuKeyDown}
          className="absolute end-0 top-full z-40 mt-2 w-48 rounded-lg border border-line bg-white py-1 shadow-lg"
        >
          {items.map(({ id, label, Icon }) => (
            <button
              key={id}
              type="button"
              role="menuitem"
              onClick={() => {
                setOpen(false)
                if (onSelect) onSelect(id)
                else if (id === 'signOut') auth?.signOut()
                else if (id === 'settings') navigate('/settings')
              }}
              className={`flex w-full items-center gap-2 px-3 py-2 text-start text-[13px] outline-none hover:bg-gray-50 focus-visible:bg-gray-100 ${
                id === 'signOut' ? 'text-red-600' : 'text-ink'
              }`}
            >
              <Icon size={15} strokeWidth={1.75} aria-hidden="true" />
              {label}
            </button>
          ))}
        </div>
      )}
    </div>
  )
}
