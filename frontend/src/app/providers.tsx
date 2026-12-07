// App-wide providers: TanStack Query (no retries for 4xx answers) and toasts. The session lives in
// shared/api/session.ts and needs no provider.
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { isApiError } from '@/shared/api/client'
import { ToastProvider } from '@/shared/ui/Toast'

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      refetchOnWindowFocus: false,
      // A 4xx will not change by asking again; network and 5xx errors get one retry.
      retry: (count, error) => count < 1 && !(isApiError(error) && error.status < 500),
    },
  },
})

export function AppProviders({ children }: { children: ReactNode }) {
  return (
    <QueryClientProvider client={queryClient}>
      <ToastProvider>{children}</ToastProvider>
    </QueryClientProvider>
  )
}
