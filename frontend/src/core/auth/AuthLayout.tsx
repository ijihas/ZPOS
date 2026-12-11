// Centered card layout for sign in, sign up and password reset (Figma "Complete Your Account"): brand on top,
// language switch in the corner, a white card (560px for sign up, 440px otherwise) with the footer link inside it.
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { LanguageSwitch } from '@/shared/ui'

type Props = { title: string; subtitle?: string; children: ReactNode; footer?: ReactNode; width?: 'md' | 'lg' }

export function AuthLayout({ title, subtitle, children, footer, width = 'md' }: Props) {
  const { t } = useTranslation()
  return (
    <div className="flex min-h-full flex-col bg-[#f7f9fc]">
      <header className="flex h-14 items-center justify-between px-4 sm:px-6">
        <span className="flex items-center gap-2.5">
          <span aria-hidden="true" className="relative block size-6">
            <span className="absolute start-0 top-0 size-4 rounded-[4px] bg-brand-600" />
            <span className="absolute end-0 bottom-0 size-4 rounded-[4px] bg-brand-400/90 ring-2 ring-[#f7f9fc]" />
          </span>
          <span className="text-sm font-semibold text-ink">{t('topBar.brand')}</span>
        </span>
        <LanguageSwitch />
      </header>
      <main className="flex flex-1 items-start justify-center px-4 pt-4 pb-12 sm:pt-10">
        <div className={`w-full ${width === 'lg' ? 'max-w-[560px]' : 'max-w-[440px]'} rounded-2xl bg-white p-6 shadow-[0_8px_32px_rgba(20,31,51,0.07)] sm:p-10`}>
          <h1 className="text-xl font-semibold text-ink sm:text-2xl">{title}</h1>
          {subtitle && <p className="mt-1 text-xs leading-[18px] text-slate-500">{subtitle}</p>}
          <div className="mt-5">{children}</div>
          {footer && <div className="mt-5 text-center text-xs text-slate-500">{footer}</div>}
        </div>
      </main>
    </div>
  )
}
