import { Outlet } from 'react-router'
import { NavigationProvider } from '@/shared/navigation/NavigationProvider'
import { UniversalSearchDialog } from '@/shared/navigation/UniversalSearch'

export function AppShell() {
  return <NavigationProvider><UniversalSearchDialog/><Outlet/></NavigationProvider>
}
