// The two sign-up dialogs from Figma: "Setting up your account" (spinner, cannot be dismissed) while the account is
// created, then "Account Created" with a green check and "Continue to Dashboard".
import { AnimatePresence, motion, useReducedMotion } from 'framer-motion'
import { ArrowRight, Check } from 'lucide-react'
import { useEffect, useId, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { Spinner } from '@/shared/ui'

export type SignupStatus = 'closed' | 'settingUp' | 'created'

export function SignupStatusDialog({ status, onContinue }: { status: SignupStatus; onContinue: () => void }) {
  const { t } = useTranslation('auth')
  const titleId = useId()
  const bodyId = useId()
  const panelRef = useRef<HTMLDivElement>(null)
  const reduceMotion = useReducedMotion()

  // Move focus into the dialog (the Continue button once created) and keep Tab inside it.
  useEffect(() => {
    if (status === 'closed') return
    const panel = panelRef.current
    ;(panel?.querySelector<HTMLElement>('[data-autofocus]') ?? panel)?.focus()
    const trap = (e: KeyboardEvent) => {
      if (e.key !== 'Tab') return
      e.preventDefault()
      ;(panel?.querySelector<HTMLElement>('[data-autofocus]') ?? panel)?.focus()
    }
    document.addEventListener('keydown', trap)
    return () => document.removeEventListener('keydown', trap)
  }, [status])

  const created = status === 'created'
  return (
    <AnimatePresence>
      {status !== 'closed' && (
        <motion.div
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4"
          initial={reduceMotion ? false : { opacity: 0 }}
          animate={{ opacity: 1 }}
          exit={{ opacity: 0 }}
        >
          <motion.div
            ref={panelRef}
            role={created ? 'alertdialog' : 'dialog'}
            aria-modal="true"
            aria-labelledby={titleId}
            aria-describedby={bodyId}
            aria-busy={!created}
            tabIndex={-1}
            className="flex w-full max-w-[400px] flex-col items-center gap-4 rounded-2xl bg-white p-8 text-center shadow-[0_8px_32px_rgba(20,31,51,0.12)] outline-none"
            initial={reduceMotion ? false : { opacity: 0, y: 8, scale: 0.98 }}
            animate={{ opacity: 1, y: 0, scale: 1 }}
            exit={reduceMotion ? undefined : { opacity: 0, y: 8, scale: 0.98 }}
          >
            {created && (
              <span className="flex size-14 items-center justify-center rounded-full bg-emerald-50">
                <span className="flex size-9 items-center justify-center rounded-full bg-emerald-500 text-white">
                  <Check size={20} strokeWidth={3} aria-hidden="true" />
                </span>
              </span>
            )}
            <div>
              <h2 id={titleId} className="text-lg font-semibold text-ink">
                {created ? t('signup.done.title') : t('signup.settingUp.title')}
              </h2>
              <p id={bodyId} className="mt-1 text-xs leading-[18px] text-slate-500">
                {created ? t('signup.done.body') : t('signup.settingUp.body')}
              </p>
            </div>
            {created ? (
              <button
                type="button"
                data-autofocus
                onClick={onContinue}
                className="focus-ring inline-flex h-10 w-full items-center justify-center gap-2 rounded-lg bg-brand-600 text-[13px] font-semibold text-white hover:bg-brand-700"
              >
                {t('signup.done.continue')}
                <ArrowRight size={16} aria-hidden="true" className="rtl:-scale-x-100" />
              </button>
            ) : (
              <span
                role="status"
                className="inline-flex h-10 w-full items-center justify-center gap-2 rounded-lg bg-brand-600 text-[13px] font-semibold text-white"
              >
                <Spinner />
                {t('signup.submitting')}
              </span>
            )}
          </motion.div>
        </motion.div>
      )}
    </AnimatePresence>
  )
}
