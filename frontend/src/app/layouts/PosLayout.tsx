// Full-screen, touch-friendly shell for the till, waiter and kitchen screens.
import { Link, Outlet } from 'react-router'
import { useOnlineStatus } from '@/shared/hooks/useOnlineStatus'
import { UniversalSearchTrigger } from '@/shared/navigation/UniversalSearch'

export function PosLayout() {
  const online = useOnlineStatus()

  return <>
    <div className="flex h-full flex-col bg-white">
      <header className="flex h-14 items-center justify-between border-b border-slate-200 px-4">
        <Link to="/" className="text-sm font-medium text-brand-600 hover:text-brand-700">
          ← Back office
        </Link>
        <UniversalSearchTrigger className="mx-4 max-w-md"/>
        <span className={`text-xs font-medium ${online ? 'text-emerald-600' : 'text-amber-600'}`}>
          {online ? 'Online' : 'Offline — changes will sync later'}
        </span>
      </header>
      <main className="flex-1 overflow-hidden">
        <Outlet />
      </main>
    </div>
  </>
}
