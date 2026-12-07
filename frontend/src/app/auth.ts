// Auth context shape and hook; the provider lives in providers.tsx.
import { createContext, useContext } from 'react'

export type AuthState = {
  token: string | null
  isAuthenticated: boolean
  signIn: (token: string) => void
  signOut: () => void
}

export const AuthContext = createContext<AuthState | null>(null)

export function useAuth(): AuthState {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used inside <AppProviders>')
  return ctx
}
