// Centered card layout for sign in, sign up and password reset: brand on top, language switch in the corner.
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { LanguageSwitch } from '@/shared/ui'

export function AuthLayout({ title, subtitle, children, footer }: { title: string; subtitle?: string; children: ReactNode; footer?: ReactNode }) {
  const { t } = useTranslation()
  return (
    <div className="flex min-h-full flex-col bg-page">
      <header className="flex h-14 items-center justify-between px-4 sm:px-6">
        <span className="flex items-center gap-2.5">
          <span aria-hidden="true" className="relative block size-6">
            <span className="absolute start-0 top-0 size-4 rounded-[4px] bg-brand-600" />
            <span className="absolute end-0 bottom-0 size-4 rounded-[4px] bg-brand-400/90 ring-2 ring-page" />
          </span>
          <span className="text-sm font-semibold text-ink">{t('topBar.brand')}</span>
        </span>
        <LanguageSwitch />
      </header>
      <main className="flex flex-1 items-start justify-center px-4 pt-6 pb-12 sm:pt-12">
        <div className="w-full max-w-[400px]">
          <div className="rounded-xl border border-line bg-white p-6 sm:p-7">
            <h1 className="text-lg font-bold text-ink">{title}</h1>
            {subtitle && <p className="mt-1 text-[13px] text-muted">{subtitle}</p>}
            <div className="mt-5">{children}</div>
          </div>
          {footer && <div className="mt-4 text-center text-[13px] text-muted">{footer}</div>}
        </div>
      </main>
    </div>
  )
}
