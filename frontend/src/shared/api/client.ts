// Fetch wrapper for /api: bearer token, Accept-Language, refresh (via the httpOnly cookie) on expiry or 401, and
// problem-details errors (code, localized title, field errors) as ApiError.
import i18n from 'i18next'
import { getSession, reloadSession, setSession, type Session } from './session'

/** RFC 9457 problem body as the API sends it (see backend ProblemDetailsDefaults). */
export type Problem = {
  status?: number
  title?: string
  code?: string
  args?: Record<string, unknown>
  /** Field → localized messages (validation.failed). */
  errors?: Record<string, string[]>
  /** Field → raw message codes. */
  fieldCodes?: Record<string, string[]>
}

export class ApiError extends Error {
  readonly status: number
  readonly problem: Problem

  constructor(status: number, problem: Problem) {
    super(problem.title ?? `Request failed with status ${status}`)
    this.status = status
    this.problem = problem
  }

  /** The response body as sent (screens that read title/detail/errors themselves use this). */
  get body(): unknown {
    return this.problem
  }

  get code(): string | undefined {
    return this.problem.code
  }

  /** First message for a form field (server field names are camelCase, like the request). */
  fieldError(field: string): string | undefined {
    return this.problem.errors?.[field]?.[0]
  }
}

export const isApiError = (error: unknown): error is ApiError => error instanceof ApiError

/** The current access token (SignalR, and screens that only call the API when signed in). */
export const getAuthToken = (): string | null => getSession()?.accessToken ?? null

const REFRESH_MARGIN_MS = 30_000
let refreshing: Promise<Session | null> | null = null

const expiresSoon = (session: Session) => Date.parse(session.accessTokenExpiresAt) - Date.now() < REFRESH_MARGIN_MS

/** Runs fn while holding a lock shared by every tab, so two tabs never rotate the same refresh cookie at once. */
function withRefreshLock<T>(fn: () => Promise<T>): Promise<T> {
  return navigator.locks ? navigator.locks.request('possaas.refresh', fn) : fn()
}

/**
 * Gets a new access token from the refresh cookie, once, even when several requests (or tabs) need it at the same time.
 * A tab that waited for the lock first checks whether another tab already refreshed: reusing a rotated cookie would be
 * treated as theft and end the session (D-010).
 */
export function refreshSession(staleAccessToken?: string): Promise<Session | null> {
  refreshing ??= withRefreshLock(async () => {
    const latest = reloadSession()
    if (!latest) return null
    if (latest.accessToken !== staleAccessToken && !expiresSoon(latest)) return latest
    try {
      const response = await fetch('/api/auth/refresh', {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Accept-Language': i18n.language },
      })
      if (!response.ok) {
        // Expired, revoked or reused elsewhere: the session is over.
        setSession(null)
        return null
      }
      const next = (await response.json()) as Session
      setSession(next)
      return next
    } catch {
      // Network error: keep the session, the request will fail on its own.
      return getSession()
    }
  }).finally(() => {
    refreshing = null
  })
  return refreshing
}


type RequestOptions = RequestInit & { anonymous?: boolean; asBlob?: boolean }

async function send(path: string, init: RequestOptions, session: Session | null): Promise<Response> {
  const headers = new Headers(init.headers)
  headers.set('Accept-Language', i18n.language)
  if (session && !init.anonymous) headers.set('Authorization', `Bearer ${session.accessToken}`)
  // JSON unless the body is a form (multipart): the browser then sets the type with its boundary.
  if (init.body && !(init.body instanceof FormData) && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json')
  return fetch(`/api${path}`, { ...init, headers })
}

export async function apiFetch<T>(path: string, init: RequestOptions = {}): Promise<T> {
  let session = getSession()
  if (session && !init.anonymous && expiresSoon(session)) session = await refreshSession(session.accessToken)

  let response = await send(path, init, session)
  if (response.status === 401 && session && !init.anonymous) {
    session = await refreshSession(session.accessToken)
    if (session) response = await send(path, init, session)
  }

  if (init.asBlob && response.ok) return (await response.blob()) as T

  const isJson = response.headers.get('Content-Type')?.includes('json')
  const body: unknown = response.status === 204 ? undefined : isJson ? await response.json() : await response.text()

  if (!response.ok) {
    const problem: Problem = isJson && body && typeof body === 'object' ? (body as Problem) : { status: response.status, title: typeof body === 'string' && body ? body : undefined }
    throw new ApiError(response.status, problem)
  }
  return body as T
}

const json = (data: unknown) => (data === undefined ? undefined : JSON.stringify(data))

export const api = {
  get: <T>(path: string) => apiFetch<T>(path),
  post: <T>(path: string, data?: unknown, options?: RequestOptions) => apiFetch<T>(path, { ...options, method: 'POST', body: json(data) }),
  put: <T>(path: string, data?: unknown) => apiFetch<T>(path, { method: 'PUT', body: json(data) }),
  delete: <T>(path: string) => apiFetch<T>(path, { method: 'DELETE' }),
  /** A file from the API (CSV export, attachment), fetched with the session like any other call. */
  blob: (path: string) => apiFetch<Blob>(path, { asBlob: true }),
  /** multipart/form-data POST with one file under `field` (e.g. a logo). */
  upload: <T>(path: string, file: File, field = 'file') => {
    const form = new FormData()
    form.append(field, file)
    return apiFetch<T>(path, { method: 'POST', body: form })
  },
}
