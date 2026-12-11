// Page building blocks: header with actions, empty state, inline spinner, full-page loader.
import { LoaderCircle, type LucideIcon } from 'lucide-react'
import type { ReactNode } from 'react'

export function PageHeader({ title, description, actions }: { title: string; description?: string; actions?: ReactNode }) {
  return (
    <div className="mb-5 flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
      <div className="min-w-0">
        <h1 className="text-lg font-bold text-ink">{title}</h1>
        {description && <p className="mt-0.5 text-[13px] text-muted">{description}</p>}
      </div>
      {actions && <div className="flex shrink-0 flex-wrap gap-2">{actions}</div>}
    </div>
  )
}

export function EmptyState({ icon: Icon, title, body, action }: { icon: LucideIcon; title: string; body?: string; action?: ReactNode }) {
  return (
    <div className="flex flex-col items-center rounded-xl border border-dashed border-line bg-white px-6 py-10 text-center">
      <span aria-hidden="true" className="flex size-10 items-center justify-center rounded-[10px] bg-brand-50 text-brand-600">
        <Icon size={18} strokeWidth={1.75} />
      </span>
      <p className="mt-3 text-[13px] font-semibold text-ink">{title}</p>
      {body && <p className="mt-1 max-w-sm text-xs text-muted">{body}</p>}
      {action && <div className="mt-4">{action}</div>}
    </div>
  )
}

export function Spinner({ className = '', label }: { className?: string; label?: string }) {
  return (
    <LoaderCircle
      size={16}
      strokeWidth={2}
      role={label ? 'status' : undefined}
      aria-label={label}
      aria-hidden={label ? undefined : true}
      className={`animate-spin motion-reduce:animate-none ${className}`}
    />
  )
}

export function FullPageLoader({ label }: { label: string }) {
  return (
    <div className="flex h-full min-h-[50vh] items-center justify-center text-muted">
      <Spinner label={label} className="size-6" />
    </div>
  )
}
