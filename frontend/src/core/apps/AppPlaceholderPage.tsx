// Placeholder for /apps/:key until each application's screens exist.
import { ArrowLeft } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router'
import { TopBar } from '@/shared/ui'

export default function AppPlaceholderPage() {
  const { key = '' } = useParams()
  const { t } = useTranslation()
  const name = t(`apps.${key}.name`, { defaultValue: key })

  return (
    <div className="min-h-full bg-page">
      <TopBar userName="Admin User" unreadNotifications={3} current={name} />
      <main className="mx-auto max-w-[1280px] px-4 py-6 sm:px-6">
        <Link to="/" className="focus-ring inline-flex items-center gap-1.5 rounded-md text-[13px] font-medium text-brand-600 hover:text-brand-700">
          <ArrowLeft size={16} strokeWidth={1.75} aria-hidden="true" className="rtl:-scale-x-100" />
          {t('appPage.back')}
        </Link>
        <h1 className="mt-3 text-[22px] font-bold text-ink">{name}</h1>
        <p className="mt-1 text-[13px] text-muted">{t('appPage.comingSoon')}</p>
      </main>
    </div>
  )
}
