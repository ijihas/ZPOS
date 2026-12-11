// Form controls with label, hint and error wired for screen readers (aria-invalid / aria-describedby).
// They forward refs so react-hook-form's register() works directly.
import { useId, type InputHTMLAttributes, type ReactNode, type Ref, type SelectHTMLAttributes } from 'react'

type FieldProps = { label: string; error?: string; hint?: ReactNode; optional?: string }

const control = (invalid: boolean) =>
  `mt-1.5 h-9 w-full rounded-lg border bg-white px-3 text-[13px] text-ink placeholder:text-muted transition-colors focus:ring-2 focus:outline-none disabled:bg-gray-50 disabled:text-muted ${
    invalid ? 'border-red-400 focus:border-red-500 focus:ring-red-100' : 'border-line hover:border-gray-300 focus:border-brand-500 focus:ring-brand-100'
  }`

function Wrapper({ id, label, error, hint, optional, children }: FieldProps & { id: string; children: ReactNode }) {
  return (
    <div>
      <label htmlFor={id} className="flex items-baseline justify-between gap-2 text-[13px] font-medium text-ink">
        {label}
        {optional && <span className="text-[11px] font-normal text-muted">{optional}</span>}
      </label>
      {children}
      {error ? (
        <p id={`${id}-error`} className="mt-1 text-xs text-red-600">
          {error}
        </p>
      ) : (
        hint && (
          <p id={`${id}-hint`} className="mt-1 text-xs text-muted">
            {hint}
          </p>
        )
      )}
    </div>
  )
}

const describedBy = (id: string, error?: string, hint?: ReactNode) => (error ? `${id}-error` : hint ? `${id}-hint` : undefined)

type TextFieldProps = FieldProps & InputHTMLAttributes<HTMLInputElement> & { ref?: Ref<HTMLInputElement> }

export function TextField({ label, error, hint, optional, id, className = '', ref, ...props }: TextFieldProps) {
  const generated = useId()
  const fieldId = id ?? generated
  return (
    <Wrapper id={fieldId} label={label} error={error} hint={hint} optional={optional}>
      <input
        ref={ref}
        id={fieldId}
        aria-invalid={!!error}
        aria-describedby={describedBy(fieldId, error, hint)}
        className={`${control(!!error)} ${className}`}
        {...props}
      />
    </Wrapper>
  )
}

type SelectFieldProps = FieldProps & SelectHTMLAttributes<HTMLSelectElement> & { ref?: Ref<HTMLSelectElement> }

export function SelectField({ label, error, hint, optional, id, className = '', children, ref, ...props }: SelectFieldProps) {
  const generated = useId()
  const fieldId = id ?? generated
  return (
    <Wrapper id={fieldId} label={label} error={error} hint={hint} optional={optional}>
      <select
        ref={ref}
        id={fieldId}
        aria-invalid={!!error}
        aria-describedby={describedBy(fieldId, error, hint)}
        className={`${control(!!error)} pe-8 ${className}`}
        {...props}
      >
        {children}
      </select>
    </Wrapper>
  )
}

type CheckboxProps = InputHTMLAttributes<HTMLInputElement> & { label: ReactNode; description?: ReactNode; ref?: Ref<HTMLInputElement> }

export function Checkbox({ label, description, className = '', ref, ...props }: CheckboxProps) {
  return (
    <label className={`flex cursor-pointer items-start gap-2.5 text-[13px] text-ink has-[:disabled]:cursor-not-allowed has-[:disabled]:opacity-60 ${className}`}>
      <input ref={ref} type="checkbox" className="focus-ring mt-0.5 size-4 shrink-0 rounded border-gray-300 accent-brand-600" {...props} />
      <span className="min-w-0">
        <span className="block">{label}</span>
        {description && <span className="block text-xs text-muted">{description}</span>}
      </span>
    </label>
  )
}

/** Form-level error (e.g. the server's message), announced when it appears. */
export function FormError({ message }: { message?: string | null }) {
  if (!message) return null
  return (
    <p role="alert" className="rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-700">
      {message}
    </p>
  )
}
