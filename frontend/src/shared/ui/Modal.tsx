// Accessible modal dialog: Escape/backdrop close, initial focus, focus restore, reduced-motion aware.
import { AnimatePresence, motion, useReducedMotion } from 'framer-motion'
import { useEffect, useId, useRef, type ReactNode } from 'react'

type Props = {
  open: boolean
  title: string
  onClose: () => void
  children: ReactNode
  footer?: ReactNode
  /** md (default) for confirmations, lg for forms with more content. */
  size?: 'md' | 'lg'
}

export function Modal({ open, title, onClose, children, footer, size = 'md' }: Props) {
  const titleId = useId()
  const dialogRef = useRef<HTMLDivElement>(null)
  const reduceMotion = useReducedMotion()

  useEffect(() => {
    if (!open) return
    const previouslyFocused = document.activeElement as HTMLElement | null
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onClose()
    document.addEventListener('keydown', onKey)
    // Focus the first focusable control (or the dialog itself).
    const first = dialogRef.current?.querySelector<HTMLElement>('button, [href], input, select, textarea')
    ;(first ?? dialogRef.current)?.focus()
    return () => {
      document.removeEventListener('keydown', onKey)
      previouslyFocused?.focus()
    }
  }, [open, onClose])

  const panelMotion = reduceMotion
    ? {}
    : { initial: { opacity: 0, y: 8, scale: 0.98 }, animate: { opacity: 1, y: 0, scale: 1 }, exit: { opacity: 0, y: 8, scale: 0.98 } }

  return (
    <AnimatePresence>
      {open && (
        <motion.div
          className="fixed inset-0 z-50 flex items-center justify-center bg-gray-900/40 p-4"
          initial={reduceMotion ? false : { opacity: 0 }}
          animate={{ opacity: 1 }}
          exit={{ opacity: 0 }}
          onClick={onClose}
        >
          <motion.div
            ref={dialogRef}
            role="dialog"
            aria-modal="true"
            aria-labelledby={titleId}
            tabIndex={-1}
            className={`max-h-[calc(100dvh-2rem)] w-full overflow-y-auto ${size === 'lg' ? 'max-w-2xl' : 'max-w-md'} rounded-xl border border-line bg-white p-5 text-start shadow-xl outline-none`}
            onClick={(e) => e.stopPropagation()}
            {...panelMotion}
          >
            <h2 id={titleId} className="text-base font-semibold text-ink">
              {title}
            </h2>
            <div className="mt-2 text-[13px] text-muted">{children}</div>
            {footer && <div className="mt-5 flex justify-end gap-3">{footer}</div>}
          </motion.div>
        </motion.div>
      )}
    </AnimatePresence>
  )
}
