// App-wide providers: TanStack Query client and the auth context, backed by the signed-in session.
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { useMemo, type ReactNode } from 'react'
import { AuthContext, type AuthState } from '@/app/auth'
import { logout } from '@/core/auth/api'
import { useSession } from '@/shared/api/session'

const queryClient = new QueryClient({
  defaultOptions: {
    queries: { staleTime: 30_000, retry: 1, refetchOnWindowFocus: false },
  },
})

function AuthProvider({ children }: { children: ReactNode }) {
  const session = useSession()
  const value = useMemo<AuthState>(
    () => ({
      token: session?.accessToken ?? null,
      isAuthenticated: session !== null,
      signOut: () => void logout(queryClient),
    }),
    [session],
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
