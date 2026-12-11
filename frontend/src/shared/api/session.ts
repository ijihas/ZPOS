// The signed-in session (access token + company/branch scope), persisted in localStorage and observable from React.
// The refresh token is not here: the API keeps it in an httpOnly cookie that page scripts cannot read (DECISIONS D-017).
import { useSyncExternalStore } from 'react'

/** Mirrors the API's AuthTokensResponse (POST /api/auth/login, /signup, /refresh, /select-company, /pin-login). */
export type Session = {
  accessToken: string
  accessTokenExpiresAt: string
  refreshTokenExpiresAt: string
  userId: string
  /** Null for a user token (after login/signup, before a company is selected). */
  companyId: string | null
  branchId: string | null
  allBranches: boolean
  branchIds: string[]
  permissions: string[]
  isPlatformAdmin: boolean
}

const STORAGE_KEY = 'possaas.session'
const listeners = new Set<() => void>()

function read(): Session | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    return raw ? (JSON.parse(raw) as Session) : null
  } catch {
    return null
  }
}

let current: Session | null = read()

function emit() {
  for (const listener of listeners) listener()
}

export function getSession(): Session | null {
  return current
}

/** Re-reads the stored session (another tab may have refreshed it) and adopts it. */
export function reloadSession(): Session | null {
  const stored = read()
  if (stored?.accessToken !== current?.accessToken) {
    current = stored
    emit()
  }
  return current
}

export function setSession(next: Session | null): void {
  current = next
  try {
    if (next) localStorage.setItem(STORAGE_KEY, JSON.stringify(next))
    else localStorage.removeItem(STORAGE_KEY)
  } catch {
    // Storage unavailable: the session then lasts until the tab closes.
  }
  emit()
}

// Another tab signed in, switched company or signed out: follow it.
window.addEventListener('storage', (e) => {
  if (e.key !== STORAGE_KEY) return
  current = read()
  emit()
})

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export function useSession(): Session | null {
  return useSyncExternalStore(subscribe, getSession)
}

/** Owner holds "*"; everyone else needs the exact permission key. */
export function hasPermission(session: Session | null, permission: string): boolean {
  return !!session && (session.permissions.includes('*') || session.permissions.includes(permission))
}

export function usePermission(permission: string): boolean {
  return hasPermission(useSession(), permission)
}
