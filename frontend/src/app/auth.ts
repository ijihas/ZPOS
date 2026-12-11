// Auth context shape and hook; the provider lives in providers.tsx (backed by the session in shared/api/session).
import { createContext, useContext } from 'react'

export type AuthState = {
  token: string | null
  isAuthenticated: boolean
  signOut: () => void
}

export const AuthContext = createContext<AuthState | null>(null)

export function useAuth(): AuthState {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used inside <AppProviders>')
  return ctx
}
