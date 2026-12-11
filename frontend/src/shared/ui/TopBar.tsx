// Full-width app bar: logo + breadcrumb on the start side; search, notifications, help, language and user on the end.
import { CircleHelp } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { UniversalSearchTrigger } from '@/shared/navigation/UniversalSearch'
import { IconButton } from './IconButton'
import { LanguageSwitch } from './LanguageSwitch'
import { NotificationBell } from './NotificationBell'
import { UserMenu } from './UserMenu'

type Props = { userName: string; unreadNotifications: number; current: string }

export function TopBar({ userName, unreadNotifications, current }: Props) {
  const { t } = useTranslation()

  return (
    <header className="sticky top-0 z-30 border-b border-line bg-white">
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

        <div className="ms-auto flex items-center gap-1 sm:gap-2">
          <UniversalSearchTrigger className="hidden w-56 md:flex lg:w-64"/>
          <UniversalSearchTrigger compact className="md:hidden"/>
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
          <UserMenu name={userName} />
        </div>
      </div>
    </header>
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
