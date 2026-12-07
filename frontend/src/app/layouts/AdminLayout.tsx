// Back-office shell: sidebar navigation for core features and installed modules.
import { NavLink, Outlet } from 'react-router'
import { installedModules } from '@/app/modules'

const coreLinks = [
  { to: '/', label: 'Dashboard', end: true },
  { to: '/catalog', label: 'Catalog' },
  { to: '/customers', label: 'Customers' },
  { to: '/orders', label: 'Orders' },
  { to: '/reports', label: 'Reports' },
  { to: '/settings', label: 'Settings' },
]

const linkClass = ({ isActive }: { isActive: boolean }) =>
  `block rounded-lg px-3 py-2 text-sm font-medium transition-colors ${
    isActive ? 'bg-brand-50 text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'
  }`

export function AdminLayout() {
  return (
    <div className="flex h-full">
      <aside className="flex w-60 shrink-0 flex-col border-r border-slate-200 bg-white p-4">
        <div className="mb-6 px-3 text-lg font-semibold text-brand-600">POS SaaS</div>
        <nav className="space-y-1">
          {coreLinks.map((l) => (
            <NavLink key={l.to} to={l.to} end={l.end} className={linkClass}>
              {l.label}
            </NavLink>
          ))}
        </nav>
        <div className="mt-6 mb-2 px-3 text-xs font-semibold uppercase tracking-wide text-slate-400">Modules</div>
        <nav className="space-y-1">
          {installedModules.map((m) => (
            <NavLink key={m.key} to={m.path} className={linkClass}>
              {m.name}
            </NavLink>
          ))}
        </nav>
        <NavLink to="/pos" className="mt-auto rounded-lg bg-brand-600 px-3 py-2 text-center text-sm font-medium text-white hover:bg-brand-700">
          Open POS
        </NavLink>
      </aside>
      <main className="flex-1 overflow-y-auto bg-white p-8">
        <Outlet />
      </main>
    </div>
  )
}
