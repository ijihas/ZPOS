// Password policy (spec 4.1), the same rules as backend PasswordPolicy: 8+ characters with an uppercase letter,
// a lowercase letter, a number and a special character. Used for sign-up and staff passwords.
import { z } from 'zod'

export const MIN_PASSWORD_LENGTH = 8

export const PASSWORD_RULES = [
  { key: 'length', test: (v: string) => v.length >= MIN_PASSWORD_LENGTH, message: 'validation.passwordTooShort' },
  { key: 'uppercase', test: (v: string) => /\p{Lu}/u.test(v), message: 'validation.passwordUppercase' },
  { key: 'lowercase', test: (v: string) => /\p{Ll}/u.test(v), message: 'validation.passwordLowercase' },
  { key: 'number', test: (v: string) => /\d/.test(v), message: 'validation.passwordDigit' },
  { key: 'special', test: (v: string) => /[^\p{L}\d\s]/u.test(v), message: 'validation.passwordSpecial' },
] as const

export type PasswordRuleKey = (typeof PASSWORD_RULES)[number]['key']

/** 0–3 for the strength meter: 0 empty, 1 weak, 2 fair, 3 strong (every rule met). */
export function passwordStrength(value: string): 0 | 1 | 2 | 3 {
  if (!value) return 0
  const met = PASSWORD_RULES.filter((r) => r.test(value)).length
  return met === PASSWORD_RULES.length ? 3 : met >= 3 ? 2 : 1
}

/** zod schema: the first unmet rule's i18n key is the message. */
export const passwordSchema = z.string().superRefine((value, ctx) => {
  const failed = PASSWORD_RULES.find((r) => !r.test(value))
  if (failed) ctx.addIssue({ code: 'custom', message: failed.message })
})
