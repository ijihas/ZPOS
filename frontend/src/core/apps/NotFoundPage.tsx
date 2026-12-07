// Unknown URL: say so and offer the way back to the launcher.
import { MapPinOff } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { EmptyState } from '@/shared/ui'

export default function NotFoundPage() {
  const { t } = useTranslation('common')
  return (
    <div className="mx-auto max-w-lg px-4 py-16">
      <EmptyState
        icon={MapPinOff}
        title={t('notFound.title')}
        body={t('notFound.body')}
        action={
          <Link to="/" className="focus-ring rounded text-[13px] font-medium text-brand-600 hover:text-brand-700">
            {t('guards.backToLauncher')}
          </Link>
        }
      />
    </div>
  )
}
