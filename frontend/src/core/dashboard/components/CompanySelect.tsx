// Searchable company picker following the ARIA combobox pattern (type to filter, arrows, Enter, Escape).
import { Check, ChevronDown, Search } from 'lucide-react'
import { useEffect, useId, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { Company } from '../data/types'

type Props = {
  companies: Company[]
  selectedId?: string
  onSelect: (companyId: string) => void
  disabled?: boolean
}

export function CompanySelect({ companies, selectedId, onSelect, disabled }: Props) {
  const { t } = useTranslation()
  const listId = useId()
  const rootRef = useRef<HTMLDivElement>(null)
  const [query, setQuery] = useState('')
  const [open, setOpen] = useState(false)
  const [active, setActive] = useState(0)

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase()
    return q ? companies.filter((c) => `${c.name} ${c.code}`.toLowerCase().includes(q)) : companies
  }, [companies, query])

  useEffect(() => {
    if (!open) return
    const onPointer = (e: PointerEvent) => !rootRef.current?.contains(e.target as Node) && setOpen(false)
    document.addEventListener('pointerdown', onPointer)
    return () => document.removeEventListener('pointerdown', onPointer)
  }, [open])

  const openList = () => {
    setOpen(true)
    setActive(Math.max(0, filtered.findIndex((c) => c.id === selectedId)))
  }

  const choose = (company: Company) => {
    onSelect(company.id)
    setQuery('')
    setOpen(false)
  }

  const onKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    switch (e.key) {
      case 'ArrowDown':
      case 'ArrowUp': {
        e.preventDefault()
        if (!open) return openList()
        const step = e.key === 'ArrowDown' ? 1 : -1
        setActive((i) => (filtered.length ? (i + step + filtered.length) % filtered.length : 0))
        break
      }
      case 'Enter':
        if (open && filtered[active]) {
          e.preventDefault()
          choose(filtered[active])
        }
        break
      case 'Escape':
        if (open) {
          e.preventDefault()
          setOpen(false)
        } else setQuery('')
        break
      case 'Tab':
        setOpen(false)
        break
    }
  }

  const optionId = (company: Company) => `${listId}-${company.id}`

  return (
    <div ref={rootRef} className="relative w-full sm:w-72">
      <Search size={16} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute start-3 top-1/2 -translate-y-1/2 text-muted" />
      <input
        type="text"
        role="combobox"
        aria-label={t('company.selectLabel')}
        aria-expanded={open}
        aria-controls={listId}
        aria-autocomplete="list"
        aria-activedescendant={open && filtered[active] ? optionId(filtered[active]) : undefined}
        placeholder={t('company.selectPlaceholder')}
        value={query}
        disabled={disabled}
        onChange={(e) => {
          setQuery(e.target.value)
          setActive(0)
          setOpen(true)
        }}
        onClick={openList}
        onKeyDown={onKeyDown}
        className="h-9 w-full rounded-lg border border-line bg-white ps-9 pe-9 text-[13px] text-ink placeholder:text-muted transition-colors hover:border-gray-300 focus:border-brand-500 focus:ring-2 focus:ring-brand-100 focus:outline-none disabled:bg-gray-50"
      />
      <ChevronDown size={14} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute end-3 top-1/2 -translate-y-1/2 text-muted" />

      {open && (
        <ul
          id={listId}
          role="listbox"
          aria-label={t('company.selectLabel')}
          className="absolute inset-x-0 top-full z-20 mt-1 max-h-64 overflow-auto rounded-lg border border-line bg-white py-1 shadow-lg"
        >
          {filtered.length === 0 && <li className="px-3 py-2 text-[13px] text-muted">{t('company.noMatches')}</li>}
          {filtered.map((company, i) => (
            <li
              key={company.id}
              id={optionId(company)}
              role="option"
              aria-selected={company.id === selectedId}
              onPointerDown={(e) => e.preventDefault()}
              onClick={() => choose(company)}
              onPointerMove={() => setActive(i)}
              className={`flex cursor-pointer items-center gap-3 px-3 py-2 text-[13px] ${i === active ? 'bg-gray-100' : ''}`}
            >
              <span className="min-w-0 flex-1">
                <span className="block truncate font-medium text-ink">{company.name}</span>
                <span className="block text-[11px] text-muted">{company.code}</span>
              </span>
              {company.id === selectedId && <Check size={16} strokeWidth={2} aria-hidden="true" className="text-brand-600" />}
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
