// Fetch wrapper for /api: bearer token, Accept-Language, refresh-token rotation on expiry or 401, and
// problem-details errors (code, localized title, field errors) as ApiError.
import i18n from 'i18next'
import { getSession, setSession, type Session } from './session'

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

  get code(): string | undefined {
    return this.problem.code
  }

  /** First message for a form field (server field names are camelCase, like the request). */
  fieldError(field: string): string | undefined {
    return this.problem.errors?.[field]?.[0]
  }
}

export const isApiError = (error: unknown): error is ApiError => error instanceof ApiError

/** Legacy accessor used by SignalR. */
export const getAuthToken = (): string | null => getSession()?.accessToken ?? null

const REFRESH_MARGIN_MS = 30_000
let refreshing: Promise<Session | null> | null = null

/** Rotates the refresh token once, even when several requests need it at the same time. */
export function refreshSession(): Promise<Session | null> {
  refreshing ??= (async () => {
    const session = getSession()
    if (!session) return null
    try {
      const response = await fetch('/api/auth/refresh', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'Accept-Language': i18n.language },
        body: JSON.stringify({ refreshToken: session.refreshToken }),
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
    } finally {
      refreshing = null
    }
  })()
  return refreshing
}

const expiresSoon = (session: Session) => Date.parse(session.accessTokenExpiresAt) - Date.now() < REFRESH_MARGIN_MS

type RequestOptions = RequestInit & { anonymous?: boolean }

async function send(path: string, init: RequestOptions, session: Session | null): Promise<Response> {
  const headers = new Headers(init.headers)
  headers.set('Accept-Language', i18n.language)
  if (session && !init.anonymous) headers.set('Authorization', `Bearer ${session.accessToken}`)
  if (init.body && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json')
  return fetch(`/api${path}`, { ...init, headers })
}

export async function apiFetch<T>(path: string, init: RequestOptions = {}): Promise<T> {
  let session = getSession()
  if (session && !init.anonymous && expiresSoon(session)) session = await refreshSession()

  let response = await send(path, init, session)
  if (response.status === 401 && session && !init.anonymous) {
    session = await refreshSession()
    if (session) response = await send(path, init, session)
  }

  const isJson = response.headers.get('Content-Type')?.includes('json')
  const body: unknown = response.status === 204 ? undefined : isJson ? await response.json() : await response.text()

  if (!response.ok) {
    const problem: Problem = isJson && body && typeof body === 'object' ? (body as Problem) : { status: response.status }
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
}
