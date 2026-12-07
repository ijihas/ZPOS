// Button with primary (solid blue), outline and ghost variants; 8px radius, visible focus ring.
import type { ButtonHTMLAttributes } from 'react'

type Props = ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: 'primary' | 'outline' | 'ghost'
  size?: 'sm' | 'md'
}

const variants = {
  primary: 'bg-brand-600 text-white hover:bg-brand-700 disabled:bg-brand-300',
  outline: 'border border-line bg-white text-ink hover:bg-gray-50 hover:border-gray-300 disabled:text-muted',
  ghost: 'text-muted hover:bg-gray-100 hover:text-ink',
}

const sizes = {
  sm: 'h-8 px-3 text-xs',
  md: 'h-9 px-3.5 text-[13px]',
}

export function Button({ variant = 'primary', size = 'md', className = '', type = 'button', ...props }: Props) {
  return (
    <button
      type={type}
      className={`focus-ring inline-flex shrink-0 items-center justify-center gap-2 rounded-lg font-medium whitespace-nowrap transition-colors disabled:cursor-not-allowed ${variants[variant]} ${sizes[size]} ${className}`}
      {...props}
    />
  )
}
