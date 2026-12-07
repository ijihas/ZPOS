// Small status pill (6px radius): success/warning/danger with a dot; neutral grey; info blue (e.g. "Coming soon").
type Tone = 'success' | 'neutral' | 'warning' | 'info' | 'danger'

const tones: Record<Tone, { badge: string; dot?: string }> = {
  success: { badge: 'bg-emerald-50 text-emerald-700', dot: 'bg-emerald-500' },
  neutral: { badge: 'bg-gray-100 text-muted' },
  warning: { badge: 'bg-amber-50 text-amber-700', dot: 'bg-amber-500' },
  info: { badge: 'bg-brand-50 text-brand-700' },
  danger: { badge: 'bg-red-50 text-red-700', dot: 'bg-red-500' },
}

export function StatusBadge({ tone, label }: { tone: Tone; label: string }) {
  const style = tones[tone]
  return (
    <span className={`inline-flex h-5 items-center gap-1.5 rounded-md px-2 text-[11px] leading-none font-medium ${style.badge}`}>
      {style.dot && <span aria-hidden="true" className={`size-1.5 rounded-full ${style.dot}`} />}
      {label}
    </span>
  )
}
