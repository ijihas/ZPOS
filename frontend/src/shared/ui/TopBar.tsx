// Full-width app bar: logo + breadcrumb on the start side; search, notifications, help, language and user on the end.
import { CircleHelp, Search, X } from 'lucide-react'
import { useRef, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { IconButton } from './IconButton'
import { LanguageSwitch } from './LanguageSwitch'
import { NotificationBell } from './NotificationBell'
import { UserMenu, type UserMenuItem } from './UserMenu'

/** When given, the top bar shows a search box wired to this value (the launcher uses it to search applications). */
export type TopBarSearch = { value: string; onChange: (value: string) => void; placeholder: string }

export type TopBarUser = { name: string; onSelect: (item: UserMenuItem) => void }

type Props = {
  user: TopBarUser
  current: string
  search?: TopBarSearch
  /** Company + branch switcher shown after the breadcrumb (inside a company). */
  context?: ReactNode
  /** Unread notifications; the notifications API arrives with a later phase, so this defaults to 0. */
  unreadNotifications?: number
}

export function TopBar({ user, current, search, context, unreadNotifications = 0 }: Props) {
  const { t } = useTranslation()
  const [mobileOpen, setMobileOpen] = useState(false)

  return (
    <header className="sticky top-0 z-30 border-b border-line bg-white print:hidden">
      <div className="flex h-14 items-center gap-4 px-4 sm:px-6">
        <Link to="/" className="focus-ring flex shrink-0 items-center gap-2.5 rounded-lg">
          <LogoMark />
          <span className="hidden text-sm font-semibold text-ink sm:inline">{t('topBar.brand')}</span>
        </Link>

        <nav aria-label={t('topBar.breadcrumb')} className="hidden min-w-0 lg:block">
          <ol className="flex items-center gap-2 border-s border-line ps-4 text-[13px]">
            <li>
              <Link to="/" className="focus-ring rounded text-muted hover:text-ink">
                {t('topBar.home')}
              </Link>
            </li>
            <li aria-hidden="true" className="text-gray-300">/</li>
            <li aria-current="page" className="truncate font-medium text-ink">
              {current}
            </li>
          </ol>
        </nav>

        {context && <div className="flex min-w-0 items-center gap-2">{context}</div>}

        <div className="ms-auto flex items-center gap-1 sm:gap-2">
          {search ? (
            <>
              <SearchBox search={search} className="hidden w-56 md:block lg:w-64" />
              <IconButton label={t('topBar.search')} className="md:hidden" aria-expanded={mobileOpen} onClick={() => setMobileOpen((o) => !o)}>
                <Search size={18} strokeWidth={1.75} />
              </IconButton>
            </>
          ) : (
            <IconButton label={t('topBar.search')}>
              <Search size={18} strokeWidth={1.75} />
            </IconButton>
          )}
          <NotificationBell unread={unreadNotifications} />
          <IconButton label={t('topBar.help')} className="hidden sm:inline-flex">
            <CircleHelp size={18} strokeWidth={1.75} />
          </IconButton>
          <div className="mx-1 hidden h-6 w-px bg-line md:block" aria-hidden="true" />
          <div className="hidden md:block">
            <LanguageSwitch />
          </div>
          <div className="md:hidden">
            <LanguageSwitch compact />
          </div>
          <UserMenu name={user.name} onSelect={user.onSelect} />
        </div>
      </div>
      {search && mobileOpen && (
        <div className="border-t border-line px-4 py-2 md:hidden">
          <SearchBox search={search} autoFocus />
        </div>
      )}
    </header>
  )
}

function SearchBox({ search, className = '', autoFocus }: { search: TopBarSearch; className?: string; autoFocus?: boolean }) {
  const { t } = useTranslation()
  const inputRef = useRef<HTMLInputElement>(null)

  return (
    <div role="search" className={`relative ${className}`}>
      <Search size={16} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute start-2.5 top-1/2 -translate-y-1/2 text-muted" />
      <input
        ref={inputRef}
        type="search"
        aria-label={search.placeholder}
        placeholder={search.placeholder}
        value={search.value}
        autoFocus={autoFocus}
        onChange={(e) => search.onChange(e.target.value)}
        onKeyDown={(e) => e.key === 'Escape' && search.onChange('')}
        className="h-8 w-full rounded-lg border border-line bg-gray-50 ps-8 pe-8 text-[13px] text-ink placeholder:text-muted transition-colors hover:border-gray-300 focus:border-brand-500 focus:bg-white focus:ring-2 focus:ring-brand-100 focus:outline-none [&::-webkit-search-cancel-button]:hidden"
      />
      {search.value && (
        <button
          type="button"
          aria-label={t('topBar.clearSearch')}
          onClick={() => {
            search.onChange('')
            inputRef.current?.focus()
          }}
          className="focus-ring absolute end-1.5 top-1/2 flex size-5 -translate-y-1/2 items-center justify-center rounded text-muted hover:text-ink"
        >
          <X size={14} strokeWidth={2} />
        </button>
      )}
    </div>
  )
}

/** Two small overlapping blue rounded squares. */
function LogoMark() {
  return (
    <span aria-hidden="true" className="relative block size-6">
      <span className="absolute start-0 top-0 size-4 rounded-[4px] bg-brand-600" />
      <span className="absolute end-0 bottom-0 size-4 rounded-[4px] bg-brand-400/90 ring-2 ring-white" />
    </span>
  )
}
