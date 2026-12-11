// Form helpers: translate zod messages (they are i18n keys), map API errors onto react-hook-form fields,
// and turn any error into a user-facing message.
import type { TFunction } from 'i18next'
import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { isApiError } from '@/shared/api/client'

/** zod schemas use keys from common:validation.* as messages; this renders one. */
export const fieldMessage = (t: TFunction, message?: string) => (message ? t(message, { ns: 'common' }) : undefined)

/** The server's localized message, or a generic one for network/unknown errors. */
export function errorMessage(t: TFunction, error: unknown): string {
  if (isApiError(error)) {
    // A gateway error, or a 5xx without the API's problem body (e.g. the dev proxy when the API is down),
    // means the API was never reached.
    const unreachable = error.status === 0 || [502, 503, 504].includes(error.status) || (error.status >= 500 && !error.problem.title)
    if (unreachable) return t('errors.network', { ns: 'common' })
    if (error.status >= 500) return t('errors.server', { ns: 'common' })
    return error.problem.title ?? t('errors.generic', { ns: 'common' })
  }
  if (error instanceof TypeError) return t('errors.network', { ns: 'common' })
  return t('errors.generic', { ns: 'common' })
}

const CONFLICT_FIELDS: Record<string, string> = {
  'auth.email_taken': 'email',
  'auth.username_taken': 'username',
}

/**
 * Puts the server's field errors (validation.failed) on the matching form fields.
 * Returns true when at least one field got an error, so the caller can skip a form-level message.
 */
export function applyServerErrors<T extends FieldValues>(error: unknown, setError: UseFormSetError<T>, fields: readonly Path<T>[]): boolean {
  if (!isApiError(error)) return false
  // Conflicts that belong to one field ("email already registered") go on that field too.
  const conflictField = (error.code ? CONFLICT_FIELDS[error.code] : undefined) as Path<T> | undefined
  if (conflictField && fields.includes(conflictField)) {
    setError(conflictField, { type: 'server', message: error.problem.title })
    return true
  }
  if (!error.problem.errors) return false
  let applied = false
  for (const field of fields) {
    const message = error.fieldError(field)
    if (message) {
      setError(field, { type: 'server', message })
      applied = true
    }
  }
  return applied
}

/** Field error text: client messages are i18n keys, server messages arrive already localized. */
export function fieldError(t: TFunction, error?: { message?: string; type?: string }): string | undefined {
  if (!error?.message) return undefined
  return error.type === 'server' ? error.message : fieldMessage(t, error.message)
}
