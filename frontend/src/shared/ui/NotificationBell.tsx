// Bell icon button with a red unread-count badge.
import { Bell } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { IconButton } from './IconButton'

export function NotificationBell({ unread }: { unread: number }) {
  const { t } = useTranslation()
  return (
    <IconButton label={unread > 0 ? t('topBar.notificationsUnread', { count: unread }) : t('topBar.notifications')} className="relative">
      <Bell size={18} strokeWidth={1.75} />
      {unread > 0 && (
        <span
          aria-hidden="true"
          className="absolute -top-0.5 -end-0.5 flex size-4 items-center justify-center rounded-full bg-red-500 text-[9px] leading-none font-semibold text-white ring-2 ring-white"
        >
          {unread > 9 ? '9+' : unread}
        </span>
      )}
    </IconButton>
  )
}
