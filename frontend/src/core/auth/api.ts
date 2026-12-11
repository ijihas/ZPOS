// Auth API (/api/auth) and the hooks that change the session: sign in/up/out, company and branch switch, PIN switch.
import { useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import i18n from 'i18next'
import { api } from '@/shared/api/client'
import { setSession, useSession, type Session } from '@/shared/api/session'

export type MeCompany = {
  id: string
  name: string
  code: string
  role: string
  branchId: string | null
  allBranches: boolean
  branchIds: string[]
  permissions: string[]
  /** Largest discount (percent) this user may give in this company (spec 5.6). */
  maxDiscountPercent: number
}

export type Me = {
  id: string
  /** Display name: the business name for an account that signed up, the person's name for staff. */
  fullName: string
  businessName: string | null
  email: string | null
  emailVerified: boolean
  username: string | null
  phoneCountryCode: string | null
  phone: string | null
  whatsAppCountryCode: string | null
  whatsAppNumber: string | null
  preferredLanguage: string
  isPlatformAdmin: boolean
  companyCount: number
  company: MeCompany | null
}

export type PinUser = { userId: string; fullName: string; role: string; locked: boolean }

/** POST /api/auth/signup (spec 4.1 step 1): account details only, no company. */
export type SignupInput = {
  businessName: string
  email: string
  phoneCountryCode: string
  phone: string
  whatsAppSameAsPhone: boolean
  whatsAppCountryCode?: string
  whatsAppNumber?: string
  password: string
  confirmPassword: string
  referralCode?: string
  preferredLanguage: string
}

export const authKeys = {
  me: (s: Session | null) => ['me', s?.userId, s?.companyId, s?.branchId] as const,
  pinUsers: (companyId: string | null) => ['pin-users', companyId] as const,
}

/** Company-scoped data belongs to the previous scope after a switch: drop it all. */
export function startSession(queryClient: QueryClient, session: Session | null) {
  queryClient.clear()
  setSession(session)
}

export function useMe() {
  const session = useSession()
  return useQuery({ queryKey: authKeys.me(session), queryFn: () => api.get<Me>('/auth/me'), enabled: !!session, staleTime: 60_000 })
}

export function useLogin() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: { login: string; password: string; rememberMe: boolean }) => api.post<Session>('/auth/login', input, { anonymous: true }),
    onSuccess: (session) => startSession(queryClient, session),
  })
}

export function useSignup() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: SignupInput) => api.post<Session>('/auth/signup', input, { anonymous: true }),
    onSuccess: (session, input) => {
      startSession(queryClient, session)
      void i18n.changeLanguage(input.preferredLanguage)
    },
  })
}

export function useForgotPassword() {
  return useMutation({ mutationFn: (email: string) => api.post<void>('/auth/forgot-password', { email }, { anonymous: true }) })
}

/** Best effort: the server revokes the cookie's session and clears it; the local session ends even if that fails. */
export async function logout(queryClient: QueryClient): Promise<void> {
  await api.post<void>('/auth/logout', undefined, { anonymous: true }).catch(() => undefined)
  startSession(queryClient, null)
}

export function useLogout() {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: () => logout(queryClient) })
}

/** select-company: a company (and optionally branch) token; the device's previous session (cookie) is revoked. */
export async function selectCompany(queryClient: QueryClient, companyId: string, branchId?: string | null): Promise<Session> {
  const session = await api.post<Session>('/auth/select-company', { companyId, branchId })
  startSession(queryClient, session)
  return session
}

export function useSelectCompany() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ companyId, branchId }: { companyId: string; branchId?: string | null }) => selectCompany(queryClient, companyId, branchId),
  })
}

export function usePinUsers() {
  const session = useSession()
  return useQuery({
    queryKey: authKeys.pinUsers(session?.companyId ?? null),
    queryFn: () => api.get<PinUser[]>('/auth/pin-users'),
    enabled: !!session?.companyId,
  })
}

export function usePinLogin() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: { userId: string; pin: string }) => api.post<Session>('/auth/pin-login', input),
    onSuccess: (session) => startSession(queryClient, session),
  })
}

export function useSetMyPin() {
  return useMutation({ mutationFn: (pin: string) => api.put<void>('/auth/me/pin', { pin }) })
}
