// Inputs for the account screens (sign up, sign in), drawn to Figma "Complete Your Account": 40px fields with a
// leading icon, a phone field with a country segment, password show/hide, a strength meter and the submit button states.
import { Check, ChevronDown, Eye, EyeOff, Lock, type LucideIcon } from 'lucide-react'
import { useId, useState, type InputHTMLAttributes, type ReactNode, type Ref } from 'react'
import { useTranslation } from 'react-i18next'
import { PASSWORD_RULES, passwordStrength } from '@/shared/password'
import { PHONE_COUNTRIES, phoneCountry } from '@/shared/phone'
import { Spinner } from '@/shared/ui'

type FieldShellProps = { id: string; label: string; error?: string; hint?: ReactNode; badge?: ReactNode; children: ReactNode }

/** Label (11px), control, then the error or a hint below it. */
export function AccountField({ id, label, error, hint, badge, children }: FieldShellProps) {
  return (
    <div className="flex flex-col gap-1">
      <div className="flex items-center gap-2">
        <label htmlFor={id} className="text-[11px] font-medium text-slate-700">
          {label}
        </label>
        {badge}
      </div>
      {children}
      {error ? (
        <p id={`${id}-error`} className="text-[11px] text-red-600">
          {error}
        </p>
      ) : (
        hint && (
          <div id={`${id}-hint`} className="text-[11px] text-slate-500">
            {hint}
          </div>
        )
      )}
    </div>
  )
}

export function OptionalBadge({ label }: { label: string }) {
  return <span className="rounded-full bg-gray-100 px-1.5 py-px text-[9px] font-medium text-slate-500">{label}</span>
}

/** The 40px input frame; focus and error states live here so inner controls can be bare. */
const fieldFrame = (invalid: boolean, disabled = false) =>
  `flex h-10 w-full items-center gap-2 rounded-[7px] border px-3 transition-colors focus-within:ring-2 ${
    disabled ? 'bg-gray-100' : 'bg-white'
  } ${invalid ? 'border-red-400 focus-within:border-red-500 focus-within:ring-red-100' : 'border-gray-300 hover:border-gray-400 focus-within:border-brand-500 focus-within:ring-brand-100'}`

const bareInput = 'h-full min-w-0 flex-1 bg-transparent text-[12px] text-ink placeholder:text-slate-400 focus:outline-none disabled:text-slate-500'

const aria = (id: string, error?: string, hint?: ReactNode) => ({
  'aria-invalid': !!error,
  'aria-describedby': error ? `${id}-error` : hint ? `${id}-hint` : undefined,
})

type IconInputProps = InputHTMLAttributes<HTMLInputElement> & {
  label: string
  icon: LucideIcon
  error?: string
  hint?: ReactNode
  badge?: ReactNode
  /** Content at the end of the field, e.g. a show/hide or "Apply" button. */
  trailing?: ReactNode
  ref?: Ref<HTMLInputElement>
}

export function IconInput({ label, icon: Icon, error, hint, badge, trailing, id, ref, disabled, ...props }: IconInputProps) {
  const generated = useId()
  const fieldId = id ?? generated
  return (
    <AccountField id={fieldId} label={label} error={error} hint={hint} badge={badge}>
      <div className={fieldFrame(!!error, disabled)}>
        <Icon size={16} strokeWidth={1.75} aria-hidden="true" className="shrink-0 text-slate-400" />
        <input ref={ref} id={fieldId} disabled={disabled} className={bareInput} {...aria(fieldId, error, hint)} {...props} />
        {trailing}
      </div>
    </AccountField>
  )
}

type PasswordInputProps = Omit<IconInputProps, 'icon' | 'type' | 'trailing'>

export function PasswordInput(props: PasswordInputProps) {
  const { t } = useTranslation('auth')
  const [visible, setVisible] = useState(false)
  const Toggle = visible ? EyeOff : Eye
  return (
    <IconInput
      {...props}
      icon={Lock}
      type={visible ? 'text' : 'password'}
      trailing={
        <button
          type="button"
          onClick={() => setVisible((v) => !v)}
          aria-label={visible ? t('fields.hidePassword') : t('fields.showPassword')}
          aria-pressed={visible}
          className="focus-ring -me-1 rounded p-1 text-slate-400 hover:text-slate-600"
        >
          <Toggle size={16} strokeWidth={1.75} aria-hidden="true" />
        </button>
      }
    />
  )
}

type PhoneInputProps = InputHTMLAttributes<HTMLInputElement> & {
  label: string
  dialCode: string
  onDialCodeChange: (dialCode: string) => void
  error?: string
  hint?: ReactNode
  ref?: Ref<HTMLInputElement>
}

/** Country segment (flag, dial code, chevron; a native select on top keeps it accessible) and the national number. */
export function PhoneInput({ label, dialCode, onDialCodeChange, error, hint, id, ref, disabled, ...props }: PhoneInputProps) {
  const { t } = useTranslation(['auth', 'companies'])
  const generated = useId()
  const fieldId = id ?? generated
  const country = phoneCountry(dialCode)
  return (
    <AccountField id={fieldId} label={label} error={error} hint={hint}>
      <div dir="ltr" className={fieldFrame(!!error, disabled)}>
        <span className="relative flex h-full shrink-0 items-center gap-1.5 border-e border-line pe-2">
          <img src={country.flag} alt="" width={18} height={12} className="h-3 w-[18px] rounded-[2px] object-cover ring-1 ring-black/5" />
          <span className="text-[11px] font-medium text-slate-700">{country.dialCode}</span>
          <ChevronDown size={11} strokeWidth={2} aria-hidden="true" className="text-slate-500" />
          <select
            value={dialCode}
            disabled={disabled}
            onChange={(e) => onDialCodeChange(e.target.value)}
            aria-label={t('fields.countryCode')}
            className="absolute inset-0 cursor-pointer opacity-0 disabled:cursor-not-allowed"
          >
            {PHONE_COUNTRIES.map((c) => (
              <option key={c.code} value={c.dialCode}>
                {t(`countries.${c.code}`, { ns: 'companies' })} ({c.dialCode})
              </option>
            ))}
          </select>
        </span>
        <input ref={ref} id={fieldId} type="tel" inputMode="tel" disabled={disabled} className={bareInput} {...aria(fieldId, error, hint)} {...props} />
      </div>
    </AccountField>
  )
}

/** Three-segment strength bar and the policy checklist (2 columns). */
export function PasswordStrength({ value }: { value: string }) {
  const { t } = useTranslation('auth')
  const strength = passwordStrength(value)
  const colors = ['bg-gray-200', 'bg-red-500', 'bg-amber-500', 'bg-emerald-500']
  const labels = ['', t('signup.strength.weak'), t('signup.strength.fair'), t('signup.strength.strong')]
  return (
    <div className="flex flex-col gap-1.5">
      <div className="flex items-center justify-between text-[10px] text-slate-500">
        <span>{t('signup.strength.label')}</span>
        {strength > 0 && <span aria-live="polite">{labels[strength]}</span>}
      </div>
      <div className="grid grid-cols-3 gap-1" aria-hidden="true">
        {[1, 2, 3].map((segment) => (
          <span key={segment} className={`h-[3px] rounded-[2px] transition-colors ${strength >= segment ? colors[strength] : 'bg-gray-200'}`} />
        ))}
      </div>
      <ul className="grid grid-cols-1 gap-x-4 gap-y-0.5 sm:grid-cols-2">
        {PASSWORD_RULES.map((rule) => {
          const met = rule.test(value)
          return (
            <li key={rule.key} className={`flex items-center gap-1.5 text-[10px] ${met ? 'text-emerald-600' : 'text-slate-500'}`}>
              {met ? (
                <Check size={10} strokeWidth={3} aria-hidden="true" />
              ) : (
                <span aria-hidden="true" className="size-2 rounded-full border border-current" />
              )}
              <span>{t(`signup.rules.${rule.key}`)}</span>
              <span className="sr-only">({met ? t('signup.rules.met') : t('signup.rules.notMet')})</span>
            </li>
          )
        })}
      </ul>
    </div>
  )
}

export type SubmitState = 'idle' | 'loading' | 'success'

/** Figma button states: default/hover blue, disabled slate, loading spinner, success green with a check. */
export function SubmitButton({ state, label, loadingLabel, successLabel, disabled }: { state: SubmitState; label: string; loadingLabel: string; successLabel?: string; disabled?: boolean }) {
  const tone =
    state === 'success'
      ? 'bg-emerald-500 text-white'
      : 'bg-brand-600 text-white hover:bg-brand-700 disabled:bg-slate-200 disabled:text-slate-500 aria-busy:disabled:bg-brand-600 aria-busy:disabled:text-white'
  return (
    <button
      type="submit"
      disabled={disabled || state !== 'idle'}
      aria-busy={state === 'loading'}
      className={`focus-ring inline-flex h-10 w-full items-center justify-center gap-2 rounded-lg text-[13px] font-semibold transition-colors disabled:cursor-not-allowed ${tone}`}
    >
      {state === 'loading' && <Spinner />}
      {state === 'success' && <Check size={16} strokeWidth={2.5} aria-hidden="true" />}
      {state === 'loading' ? loadingLabel : state === 'success' ? (successLabel ?? label) : label}
    </button>
  )
}
