import { useEffect, useMemo, useRef, useState, type ComponentType } from 'react'
import { useTranslation } from 'react-i18next'
import type { TFunction } from 'i18next'
import { useNavigate } from 'react-router'
import { Barcode, Boxes, ChevronRight, FilePlus2, FileText, Plug, ReceiptText, Search, Settings, Shirt, ShoppingCart, Utensils, Users, X } from 'lucide-react'
import type { LucideProps } from 'lucide-react'
import { api } from '@/shared/api/client'
import { useNavigation } from './NavigationProvider'
import type { NavigationScreen, SearchPage, SearchRecord } from './types'

type SearchCategory = 'All' | 'Screens & Forms' | 'Masters' | 'Transactions' | 'Reports' | 'Settings' | 'Records'
type Result = {
  id: string
  name: string
  module: string
  category: SearchCategory
  breadcrumb: string
  route: string
  icon: string
  screen?: NavigationScreen
}

const CATEGORIES: SearchCategory[] = ['All', 'Screens & Forms', 'Masters', 'Transactions', 'Reports', 'Settings', 'Records']
const ICONS: Record<string, ComponentType<LucideProps>> = {
  users: Users, boxes: Boxes, 'file-text': FileText, 'file-plus': FilePlus2, chart: FileText,
  settings: Settings, receipt: ReceiptText, barcode: Barcode, utensils: Utensils,
  'shopping-cart': ShoppingCart, shirt: Shirt, plug: Plug,
}
const RECENT_KEY = 'businesshub.navigation.recent.v1'
const HISTORY_KEY = 'businesshub.navigation.search-history.v1'

function readStringList(key: string): string[] {
  try {
    const value = JSON.parse(localStorage.getItem(key) ?? '[]')
    return Array.isArray(value) ? value.filter((item): item is string => typeof item === 'string') : []
  } catch {
    return []
  }
}

/** The screen's name in the UI language (the server sends English; unknown keys keep it). */
const screenName = (t: TFunction<'shell'>, screen: NavigationScreen) => t(`screens.${screen.key}`, { defaultValue: screen.name })

/** Matches the English and the translated name, module and category, and the keywords. */
function screenMatches(t: TFunction<'shell'>, screen: NavigationScreen, query: string) {
  const text = [screen.name, screenName(t, screen), screen.module, t(`modules.${screen.module}`, { defaultValue: screen.module }),
    screen.category, t(`categories.${screen.category}`, { defaultValue: screen.category }), ...screen.keywords].join(' ').toLocaleLowerCase()
  return text.includes(query.toLocaleLowerCase())
}

export function NavigationIcon({ name, size = 16 }: { name: string; size?: number }) {
  const Icon = ICONS[name] ?? FileText
  return <Icon size={size} aria-hidden="true"/>
}

export function UniversalSearchTrigger({ className = '', compact = false }: { className?: string; compact?: boolean }) {
  const { t } = useTranslation('shell')
  const { openSearch } = useNavigation()
  return <button type="button" onClick={openSearch} aria-label={t('search.trigger')} className={`${compact ? 'size-9 justify-center px-0' : 'h-9 w-full justify-start px-3'} inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-slate-50 text-sm text-slate-500 transition hover:border-blue-300 hover:bg-white hover:text-slate-800 focus-visible:outline focus-visible:outline-2 focus-visible:outline-blue-500 ${className}`}>
    <Search size={16} aria-hidden="true"/>
    {!compact && <><span className="flex-1 text-start">{t('search.placeholder')}</span><kbd className="rounded border border-slate-200 bg-white px-1.5 py-0.5 text-[10px] text-slate-400">Ctrl + K</kbd></>}
  </button>
}

export function UniversalSearchDialog() {
  const { t } = useTranslation('shell')
  const navigate = useNavigate()
  const { screens, registryError, searchOpen, closeSearch } = useNavigation()
  const [query, setQuery] = useState('')
  const [category, setCategory] = useState<SearchCategory>('All')
  const [records, setRecords] = useState<SearchRecord[]>([])
  const [recordError, setRecordError] = useState('')
  const [selectedIndex, setSelectedIndex] = useState(0)
  const inputRef = useRef<HTMLInputElement>(null)

  useEffect(() => {
    if (searchOpen) {
      setQuery('')
      setCategory('All')
      window.setTimeout(() => inputRef.current?.focus(), 0)
    }
  }, [searchOpen])

  useEffect(() => {
    const term = query.trim()
    if (term.length < 2) {
      setRecords([])
      setRecordError('')
      return
    }
    let active = true
    const timer = window.setTimeout(async () => {
      const endpoints = ['/customers/search', '/orders/search']
      const responses = await Promise.allSettled([
        ...endpoints.map(path => api.get<SearchPage<SearchRecord>>(`${path}?q=${encodeURIComponent(term)}&page=1&pageSize=8`).then(page => page.items)),
        // Products are the inventory items (Product Master).
        api.get<{ id: string; code: string; name: string }[]>(`/inventory/items/search?q=${encodeURIComponent(term)}`).then(items => items.slice(0, 8).map((item): SearchRecord => ({
          id: item.id, name: item.name, description: item.code, module: t('screens.products'), breadcrumb: `${t('screens.products')} › ${item.code}`, route: '/catalog', icon: 'boxes',
        }))),
      ])
      if (!active) return
      const found = responses.flatMap(response => response.status === 'fulfilled' ? response.value : [])
      setRecords(found)
      setRecordError(responses.some(response => response.status === 'rejected')
        ? t('search.restricted')
        : '')
    }, 250)
    return () => { active = false; window.clearTimeout(timer) }
  }, [query, t])

  const allResults = useMemo(() => {
    const term = query.trim()
    const matchedScreens: Result[] = screens
      .filter(screen => !term || screenMatches(t, screen, term))
      .map(screen => {
        const module = t(`modules.${screen.module}`, { defaultValue: screen.module })
        return {
          id: `screen:${screen.key}`, name: screenName(t, screen), module, category: screen.category,
          breadcrumb: `${t(`categories.${screen.category}`, { defaultValue: screen.category })} › ${module}`, route: screen.route, icon: screen.icon, screen,
        }
      })
    const matchedRecords: Result[] = records.map(record => ({
      id: `record:${record.id}`, name: record.name, module: record.module, category: 'Records' as const,
      breadcrumb: record.breadcrumb, route: record.route, icon: record.icon,
    }))
    if (term || category !== 'All') return [...matchedScreens, ...matchedRecords]
    const recent = readStringList(RECENT_KEY)
    const recentScreens = recent.map(key => matchedScreens.find(item => item.screen?.key === key)).filter((item): item is Result => Boolean(item))
    return [...recentScreens, ...matchedScreens.filter(item => !recent.includes(item.screen?.key ?? '')).slice(0, 8)]
  }, [screens, records, query, category, t])

  const visibleResults = useMemo(() => allResults.filter(result => category === 'All' || result.category === category), [allResults, category])

  useEffect(() => { setSelectedIndex(0) }, [visibleResults.length, category, query])

  const openResult = (result: Result) => {
    if (result.screen) {
      const recent = [result.screen.key, ...readStringList(RECENT_KEY).filter(key => key !== result.screen?.key)].slice(0, 8)
      try { localStorage.setItem(RECENT_KEY, JSON.stringify(recent)) } catch { /* Recent navigation is best-effort. */ }
    }
    const term = query.trim()
    if (term) {
      try { localStorage.setItem(HISTORY_KEY, JSON.stringify([term, ...readStringList(HISTORY_KEY).filter(item => item !== term)].slice(0, 8))) }
      catch { /* Search history is best-effort. */ }
    }
    closeSearch()
    navigate(result.route)
  }

  if (!searchOpen) return null
  const history = readStringList(HISTORY_KEY)

  return <div className="fixed inset-0 z-[100] flex items-start justify-center bg-slate-950/40 px-3 pt-[10vh] print:hidden" onMouseDown={event => { if (event.target === event.currentTarget) closeSearch() }}>
    <section role="dialog" aria-modal="true" aria-labelledby="universal-search-title" className="w-full max-w-2xl overflow-hidden rounded-xl border border-slate-200 bg-white shadow-2xl">
      <h2 id="universal-search-title" className="sr-only">{t('search.title')}</h2>
      <label className="flex h-14 items-center gap-3 border-b border-slate-100 px-4">
        <Search size={19} className="shrink-0 text-blue-600"/>
        <input ref={inputRef} value={query} onChange={event => setQuery(event.target.value)} onKeyDown={event => {
          if (event.key === 'ArrowDown') { event.preventDefault(); setSelectedIndex(index => Math.min(index + 1, visibleResults.length - 1)) }
          if (event.key === 'ArrowUp') { event.preventDefault(); setSelectedIndex(index => Math.max(index - 1, 0)) }
          const selected = visibleResults[selectedIndex]
          if (event.key === 'Enter' && selected) { event.preventDefault(); openResult(selected) }
        }} placeholder={t('search.placeholder')} aria-label={t('search.placeholder')} className="h-full min-w-0 flex-1 text-base outline-none placeholder:text-slate-400"/>
        <kbd className="hidden rounded border border-slate-200 px-1.5 py-1 text-[10px] text-slate-400 sm:inline">ESC</kbd>
        <button type="button" onClick={closeSearch} aria-label={t('search.close')} className="grid size-8 place-items-center rounded-md text-slate-400 hover:bg-slate-100 hover:text-slate-700"><X size={16}/></button>
      </label>
      <div role="tablist" aria-label={t('search.categoriesLabel')} className="flex gap-1 overflow-x-auto border-b border-slate-100 px-3 py-2">
        {CATEGORIES.map(item => <button key={item} type="button" role="tab" aria-selected={category === item} onClick={() => setCategory(item)} className={`shrink-0 rounded-md px-2.5 py-1.5 text-xs font-medium ${category === item ? 'bg-blue-50 text-blue-700' : 'text-slate-500 hover:bg-slate-50'}`}>{t(`categories.${item}`)}</button>)}
      </div>
      {registryError && <p role="status" className="border-b border-slate-100 px-4 py-2 text-xs text-amber-700">{registryError}</p>}
      <div className="max-h-[55vh] min-h-32 overflow-y-auto p-2" role="listbox" aria-label={t('search.results')}>
        {visibleResults.length > 0 ? visibleResults.slice(0, 30).map((result, index) => (
          <div key={result.id} role="option" aria-selected={selectedIndex === index} className={`group flex items-center gap-2 rounded-lg px-2 py-2 ${selectedIndex === index ? 'bg-blue-50' : 'hover:bg-slate-50'}`} onMouseEnter={() => setSelectedIndex(index)}>
            <button type="button" onClick={() => openResult(result)} className="flex min-w-0 flex-1 items-center gap-3 text-start">
              <span className="grid size-9 shrink-0 place-items-center rounded-lg border border-slate-200 bg-white text-slate-600"><NavigationIcon name={result.icon} size={17}/></span>
              <span className="min-w-0 flex-1"><span className="block truncate text-sm font-semibold text-slate-800">{result.name}</span><span className="block truncate text-[11px] text-slate-500">{result.breadcrumb}</span></span>
              <span className="hidden items-center gap-1 text-[10px] text-slate-400 sm:flex">{result.module}<ChevronRight size={12} className="rtl:-scale-x-100"/></span>
            </button>
          </div>
        )) : <div className="px-4 py-8 text-center text-sm text-slate-500">{query.trim().length < 2 ? t('search.minChars') : t('search.noResults')}</div>}
        {recordError && <p role="status" className="px-3 py-2 text-xs text-amber-700">{recordError}</p>}
      </div>
      {!query.trim() && history.length > 0 && <div className="border-t border-slate-100 px-4 py-2"><p className="mb-1 text-[10px] font-semibold uppercase tracking-wide text-slate-400">{t('search.recent')}</p><div className="flex flex-wrap gap-1.5">{history.slice(0, 5).map(term => <button key={term} type="button" onClick={() => setQuery(term)} className="rounded-full bg-slate-100 px-2.5 py-1 text-[11px] text-slate-600 hover:bg-blue-50 hover:text-blue-700">{term}</button>)}</div></div>}
      <footer className="flex items-center justify-between border-t border-slate-100 bg-slate-50 px-4 py-2 text-[10px] text-slate-400"><span>{t('search.keys')}</span><span>{t('search.count', { count: visibleResults.length })}</span></footer>
    </section>
  </div>
}
