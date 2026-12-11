// App-wide providers: TanStack Query client and a placeholder auth context.
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { useMemo, useState, type ReactNode } from 'react'
import { AuthContext, type AuthState } from '@/app/auth'
import { getAuthToken, setAuthToken } from '@/shared/api/client'

const queryClient = new QueryClient({
  defaultOptions: {
    queries: { staleTime: 30_000, retry: 1, refetchOnWindowFocus: false },
  },
})

// Placeholder: real login, refresh and tenant/branch selection come with the auth feature.
function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(getAuthToken)

  const value = useMemo<AuthState>(
    () => ({
      token,
      isAuthenticated: token !== null,
      signIn: (next) => {
        setAuthToken(next)
        setToken(next)
      },
      signOut: () => {
        setAuthToken(null)
        setToken(null)
      },
    }),
    [token],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function AppProviders({ children }: { children: ReactNode }) {
  return (
    <QueryClientProvider client={queryClient}>
      <AuthProvider>{children}</AuthProvider>
    </QueryClientProvider>
  )
}
