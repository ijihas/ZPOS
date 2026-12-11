// Route guards: signed in, signed out (login/sign-up pages), company selected.
import { useState } from 'react'
import { Navigate, Outlet, useLocation } from 'react-router'
import { useSession } from '@/shared/api/session'

/** Signed-in users only; others go to /login and come back afterwards. */
export function RequireAuth() {
  const session = useSession()
  const location = useLocation()
  if (!session) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  return <Outlet />
}

/**
 * Login/sign-up pages: a user who arrives already signed in goes to the launcher instead. A sign-in that happens on
 * the page is left to the page, which knows where to go next; redirecting here would unmount it first.
 */
export function GuestOnly() {
  const session = useSession()
  const [signedInOnArrival] = useState(() => session !== null)
  return session && signedInOnArrival ? <Navigate to="/" replace /> : <Outlet />
}

/** Pages inside a company need a company token; without one the launcher lets the user pick a company. */
export function RequireCompany() {
  return useSession()?.companyId ? <Outlet /> : <Navigate to="/" replace />
}
