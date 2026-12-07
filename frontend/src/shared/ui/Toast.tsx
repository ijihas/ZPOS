// Toast notifications, stacked bottom-end, auto-dismissed after 4 s and announced to screen readers.
// Plain CSS animation (no framer-motion) so the provider adds almost nothing to the first page load.
import { CircleAlert, CircleCheck, X } from 'lucide-react'
import { useCallback, useMemo, useRef, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { ToastContext, type ToastApi } from './useToast'

type Tone = 'success' | 'error'
type Toast = { id: number; tone: Tone; message: string }

const DURATION_MS = 4000
const MAX_VISIBLE = 4

export function ToastProvider({ children }: { children: ReactNode }) {
  const { t } = useTranslation('common')
  const [toasts, setToasts] = useState<Toast[]>([])
  const nextId = useRef(0)

  const dismiss = useCallback((id: number) => setToasts((list) => list.filter((x) => x.id !== id)), [])

  const push = useCallback(
    (tone: Tone, message: string) => {
      const id = ++nextId.current
      setToasts((list) => [...list.slice(-(MAX_VISIBLE - 1)), { id, tone, message }])
      window.setTimeout(() => dismiss(id), DURATION_MS)
    },
    [dismiss],
  )

  const value = useMemo<ToastApi>(() => ({ success: (m) => push('success', m), error: (m) => push('error', m) }), [push])

  return (
    <ToastContext.Provider value={value}>
      {children}
      <div aria-live="polite" className="pointer-events-none fixed end-4 bottom-4 z-[60] flex w-[min(360px,calc(100vw-2rem))] flex-col gap-2">
        {toasts.map((toast) => (
          <div
            key={toast.id}
            role={toast.tone === 'error' ? 'alert' : 'status'}
            className="toast-in pointer-events-auto flex items-start gap-2.5 rounded-lg border border-line bg-white p-3 text-[13px] text-ink shadow-lg"
          >
            {toast.tone === 'success' ? (
              <CircleCheck size={16} strokeWidth={2} aria-hidden="true" className="mt-px shrink-0 text-emerald-600" />
            ) : (
              <CircleAlert size={16} strokeWidth={2} aria-hidden="true" className="mt-px shrink-0 text-red-500" />
            )}
            <p className="min-w-0 flex-1">{toast.message}</p>
            <button type="button" aria-label={t('actions.close')} onClick={() => dismiss(toast.id)} className="focus-ring -m-1 rounded p-1 text-muted hover:text-ink">
              <X size={14} strokeWidth={2} />
            </button>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  )
}
