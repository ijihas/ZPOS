// The signed-in user for the top bar: display name and the user-menu actions (profile/settings/sign out).
import { useNavigate } from 'react-router'
import { useLogout, useMe } from '@/core/auth/api'
import { useSession } from '@/shared/api/session'
import type { TopBarUser } from '@/shared/ui/TopBar'

export function useShellUser(): TopBarUser {
  const navigate = useNavigate()
  const session = useSession()
  const me = useMe()
  const logout = useLogout()

  return {
    name: me.data?.fullName ?? '…',
    onSelect: (item) => {
      if (item === 'signOut') logout.mutate(undefined, { onSettled: () => navigate('/login', { replace: true }) })
      // Profile editing comes with company settings (Phase 3); both open the settings area for now.
      else navigate(session?.companyId ? '/settings' : '/')
    },
  }
}
