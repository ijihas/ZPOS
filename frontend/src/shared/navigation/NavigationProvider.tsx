import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api, ApiError } from '@/shared/api/client'
import type { NavigationScreen } from './types'

type NavigationContextValue = {
  screens: NavigationScreen[]
  registryError: string
  loadingScreens: boolean
  openSearch: () => void
  closeSearch: () => void
  searchOpen: boolean
}

const NavigationContext = createContext<NavigationContextValue | null>(null)

export function NavigationProvider({ children }: { children: ReactNode }) {
  const [screens, setScreens] = useState<NavigationScreen[]>([])
  const [loadingScreens, setLoadingScreens] = useState(true)
  const [registryError, setRegistryError] = useState('')
  const [searchOpen, setSearchOpen] = useState(false)

  useEffect(() => {
    let active = true
    api.get<NavigationScreen[]>('/navigation/screens').then(items => {
      if (active) {
        setScreens(items)
        setRegistryError('')
      }
    }).catch(reason => {
      if (active) setRegistryError(`Could not load the navigation registry${reason instanceof ApiError ? ` (HTTP ${reason.status})` : ''}.`)
    }).finally(() => {
      if (active) setLoadingScreens(false)
    })
    return () => { active = false }
  }, [])

  useEffect(() => {
    const handleShortcut = (event: KeyboardEvent) => {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault()
        setSearchOpen(true)
      } else if (event.key === 'Escape') {
        setSearchOpen(false)
      }
    }
    window.addEventListener('keydown', handleShortcut)
    return () => window.removeEventListener('keydown', handleShortcut)
  }, [])

  const value = useMemo<NavigationContextValue>(() => ({
    screens,
    registryError,
    loadingScreens,
    openSearch: () => setSearchOpen(true),
    closeSearch: () => setSearchOpen(false),
    searchOpen,
  }), [screens, registryError, loadingScreens, searchOpen])

  return <NavigationContext.Provider value={value}>{children}</NavigationContext.Provider>
}

export function useNavigation() {
  const context = useContext(NavigationContext)
  if (!context) throw new Error('useNavigation must be used within NavigationProvider.')
  return context
}
