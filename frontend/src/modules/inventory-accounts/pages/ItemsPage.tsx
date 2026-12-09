// Items (Figma "Product Master"): stock KPIs (products, low stock, out of stock, inventory value), search by name, code
// or barcode, filters, and the product table across all branches. Add/edit opens the item form; categories and brands
// are managed in a dialog.
import { AlertTriangle, Ban, Boxes, ChevronLeft, ChevronRight, Download, Package, Pencil, Plus, Search, Tags, Wallet } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { usePermission } from '@/shared/api/session'
import { errorMessage } from '@/shared/forms'
import { Button, EmptyState, FormError, IconButton, PageHeader, SelectField, Skeleton, useToast } from '@/shared/ui'
import { downloadFile, ITEM_PAGE_SIZE, reportCsvPath, useCategories, useItems, type ItemFilters, type ItemType, type StockState } from '../api'
import { CategoriesBrandsModal } from '../components/CategoriesBrandsModal'
import { StatusPill } from '../components/common'
import { tdClass, thClass, useFormat } from '../components/format'

export default function ItemsPage() {
  const { t } = useTranslation('inventory')
  const navigate = useNavigate()
  const toast = useToast()
  const f = useFormat()
  const canManage = usePermission('inventory.items.manage')
  const canReport = usePermission('inventory.reports.view')
  const [params, setParams] = useSearchParams()
  const [draft, setDraft] = useState(params.get('q') ?? '')
  const [organizing, setOrganizing] = useState(false)
  const filters: ItemFilters = {
    search: params.get('q') ?? '',
    categoryId: params.get('category') ?? '',
    type: (params.get('type') ?? '') as ItemType | '',
    stock: (params.get('stock') ?? '') as StockState | '',
    // 'all' in the URL shows active and inactive items; the default is active only.
    active: params.get('active') === 'all' ? '' : ((params.get('active') ?? 'true') as 'true' | 'false'),
    page: Math.max(1, Number(params.get('page') ?? 1)),
  }
  const items = useItems(filters)
  const categories = useCategories()

  function update(next: Record<string, string>) {
    setParams(
      (current) => {
        const merged = new URLSearchParams(current)
        for (const [k, v] of Object.entries(next)) {
          if (v) merged.set(k, v)
          else merged.delete(k)
        }
        if (!('page' in next)) merged.delete('page')
        return merged
      },
      { replace: true },
    )
  }

  useEffect(() => {
    if (draft.trim() === filters.search) return
    const timer = setTimeout(() => update({ q: draft.trim() }), 250)
    return () => clearTimeout(timer)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [draft])

  const data = items.data
  const pages = data ? Math.max(1, Math.ceil(data.total / ITEM_PAGE_SIZE)) : 1
  const summary = data?.summary
  const exportCsv = () => downloadFile(reportCsvPath('stock-on-hand', {}), 'stock-on-hand.csv').catch((e) => toast.error(errorMessage(t, e)))

  return (
    <section>
      <PageHeader
        title={t('items.title')}
        description={t('items.description')}
        actions={
          <div className="flex flex-wrap gap-2">
            {canManage && (
              <Button variant="outline" onClick={() => setOrganizing(true)}>
                <Tags size={15} strokeWidth={1.75} aria-hidden="true" />
                {t('items.categoriesBrands')}
              </Button>
            )}
            {canReport && (
              <Button variant="outline" onClick={exportCsv}>
                <Download size={15} strokeWidth={1.75} aria-hidden="true" />
                {t('items.export')}
              </Button>
            )}
            {canManage && (
              <Button onClick={() => navigate('/inventory/items/new')}>
                <Plus size={16} strokeWidth={2} aria-hidden="true" />
                {t('items.add')}
              </Button>
            )}
          </div>
        }
      />

      <div className="mb-5 grid grid-cols-2 gap-3 lg:grid-cols-4">
        <Kpi icon={Package} tone="text-brand-600" label={t('items.kpi.total')} value={summary ? f.qty(summary.totalItems) : null} />
        <Kpi
          icon={AlertTriangle}
          tone="text-amber-600"
          label={t('items.kpi.low')}
          value={summary ? f.qty(summary.lowStock) : null}
          note={t('items.kpi.lowNote')}
          onClick={() => update({ stock: 'Low' })}
        />
        <Kpi
          icon={Ban}
          tone="text-red-600"
          label={t('items.kpi.out')}
          value={summary ? f.qty(summary.outOfStock) : null}
          note={t('items.kpi.outNote')}
          onClick={() => update({ stock: 'Out' })}
        />
        <Kpi icon={Wallet} tone="text-emerald-600" label={t('items.kpi.value')} value={summary ? f.money(summary.inventoryValue) : null} note={t('items.kpi.valueNote')} />
      </div>

      <div className="rounded-xl border border-line bg-white">
        <div className="flex flex-col gap-3 border-b border-line p-3 lg:flex-row lg:items-end">
          <div className="relative flex-1 lg:max-w-xs">
            <Search size={16} strokeWidth={1.75} aria-hidden="true" className="pointer-events-none absolute start-3 top-1/2 -translate-y-1/2 text-muted" />
            <input
              type="search"
              value={draft}
              onChange={(e) => setDraft(e.target.value)}
              placeholder={t('items.searchPlaceholder')}
              aria-label={t('items.search')}
              className="focus-ring h-9 w-full rounded-lg border border-line ps-9 pe-3 text-[13px]"
            />
          </div>
          <div className="grid grid-cols-2 gap-2 sm:grid-cols-4 lg:flex">
            <FilterSelect label={t('items.category')} value={filters.categoryId ?? ''} onChange={(v) => update({ category: v })}>
              <option value="">{t('items.allCategories')}</option>
              {categories.data?.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name}
                </option>
              ))}
            </FilterSelect>
            <FilterSelect label={t('items.type')} value={filters.type ?? ''} onChange={(v) => update({ type: v })}>
              <option value="">{t('items.allTypes')}</option>
              {(['Stock', 'Service', 'NonStock'] as const).map((type) => (
                <option key={type} value={type}>
                  {t(`itemTypes.${type}`)}
                </option>
              ))}
            </FilterSelect>
            <FilterSelect label={t('items.stockFilter')} value={filters.stock ?? ''} onChange={(v) => update({ stock: v })}>
              <option value="">{t('items.anyStock')}</option>
              {(['InStock', 'Low', 'Out'] as const).map((s) => (
                <option key={s} value={s}>
                  {t(`status.${s}`)}
                </option>
              ))}
            </FilterSelect>
            <FilterSelect label={t('items.activeFilter')} value={params.get('active') ?? 'true'} onChange={(v) => update({ active: v === 'true' ? '' : v })}>
              <option value="true">{t('items.activeOnly')}</option>
              <option value="false">{t('items.inactiveOnly')}</option>
              <option value="all">{t('items.activeAll')}</option>
            </FilterSelect>
          </div>
          <span className="text-xs text-muted lg:ms-auto lg:pb-2" aria-live="polite">
            {data && t('items.count', { count: data.total })}
          </span>
        </div>

        {items.isError && (
          <div className="p-3">
            <FormError message={errorMessage(t, items.error)} />
          </div>
        )}
        {items.isSuccess && data?.total === 0 ? (
          <div className="p-6">
            <EmptyState
              icon={Boxes}
              title={filters.search || filters.categoryId || filters.type || filters.stock ? t('items.noMatches') : t('items.empty')}
              body={t('items.emptyBody')}
              action={canManage && <Button onClick={() => navigate('/inventory/items/new')}>{t('items.add')}</Button>}
            />
          </div>
        ) : (
          <div className="relative overflow-x-auto">
            <table className="w-full min-w-[760px] text-[13px]">
              <thead className="border-b border-line bg-gray-50/60">
                <tr>
                  <th scope="col" className={thClass}><span className="sr-only">{t('items.image')}</span></th>
                  <th scope="col" className={thClass}>{t('items.name')}</th>
                  <th scope="col" className={thClass}>{t('items.code')}</th>
                  <th scope="col" className={thClass}>{t('items.barcode')}</th>
                  <th scope="col" className={thClass}>{t('items.category')}</th>
                  <th scope="col" className={`${thClass} text-end`}>{t('items.sellingPrice')}</th>
                  <th scope="col" className={`${thClass} text-end`}>{t('items.stockQty')}</th>
                  <th scope="col" className={thClass}>{t('items.status')}</th>
                  <th scope="col" className={thClass}><span className="sr-only">{t('actions')}</span></th>
                </tr>
              </thead>
              <tbody className="divide-y divide-line">
                {items.isPending &&
                  [0, 1, 2, 3, 4].map((i) => (
                    <tr key={i}>
                      <td colSpan={9} className="px-3 py-3"><Skeleton className="h-8 w-full" /></td>
                    </tr>
                  ))}
                {data?.items.map((item) => (
                  <tr key={item.id} className={`hover:bg-gray-50/60 ${item.isActive ? '' : 'opacity-60'}`}>
                    <td className={`${tdClass} w-12`}>
                      {item.imageUrl ? (
                        <img src={item.imageUrl} alt="" className="size-9 rounded-md border border-line object-cover" loading="lazy" />
                      ) : (
                        <span aria-hidden="true" className="flex size-9 items-center justify-center rounded-md bg-gray-100 text-muted">
                          <Package size={16} strokeWidth={1.5} />
                        </span>
                      )}
                    </td>
                    <td className={tdClass}>
                      {canManage ? (
                        <Link to={`/inventory/items/${item.id}`} className="focus-ring rounded font-medium text-ink hover:text-brand-700">
                          {item.name}
                        </Link>
                      ) : (
                        <span className="font-medium text-ink">{item.name}</span>
                      )}
                      {item.nameAr && <div className="text-[11px] text-muted" dir="rtl">{item.nameAr}</div>}
                    </td>
                    <td className={`${tdClass} text-muted`} dir="ltr">{item.code}</td>
                    <td className={`${tdClass} text-muted`} dir="ltr">{item.barcode ?? '—'}</td>
                    <td className={`${tdClass} text-muted`}>{item.categoryName ?? '—'}</td>
                    <td className={`${tdClass} text-end font-medium tabular-nums`} dir="ltr">{f.money(item.sellingPrice)}</td>
                    <td
                      className={`${tdClass} text-end tabular-nums ${item.stockState === 'Out' ? 'text-red-600' : item.stockState === 'Low' ? 'text-amber-700' : 'text-ink'}`}
                      dir="ltr"
                    >
                      {item.type === 'Stock' ? `${f.qty(item.quantity)} ${item.baseUnit}` : '—'}
                    </td>
                    <td className={tdClass}>
                      {item.isActive ? <StatusPill status={item.stockState} /> : <span className="text-xs text-muted">{t('items.inactive')}</span>}
                    </td>
                    <td className={`${tdClass} text-end`}>
                      {canManage && (
                        <IconButton label={t('items.edit', { name: item.name })} onClick={() => navigate(`/inventory/items/${item.id}`)}>
                          <Pencil size={15} strokeWidth={1.75} />
                        </IconButton>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {data && data.total > 0 && (
          <div className="flex items-center justify-between border-t border-line px-3 py-2 text-xs text-muted">
            <span>{t('items.showing', { from: (filters.page - 1) * ITEM_PAGE_SIZE + 1, to: Math.min(filters.page * ITEM_PAGE_SIZE, data.total), total: data.total })}</span>
            <span className="flex gap-1">
              <IconButton label={t('previous')} disabled={filters.page <= 1} onClick={() => update({ page: String(filters.page - 1) })}>
                <ChevronLeft size={16} className="rtl:-scale-x-100" />
              </IconButton>
              <IconButton label={t('next')} disabled={filters.page >= pages} onClick={() => update({ page: String(filters.page + 1) })}>
                <ChevronRight size={16} className="rtl:-scale-x-100" />
              </IconButton>
            </span>
          </div>
        )}
      </div>

      <CategoriesBrandsModal open={organizing} onClose={() => setOrganizing(false)} />
    </section>
  )
}

function Kpi({ icon: Icon, tone, label, value, note, onClick }: { icon: typeof Package; tone: string; label: string; value: string | null; note?: string; onClick?: () => void }) {
  const body = (
    <>
      <div className="flex items-start justify-between gap-2">
        <span className="text-xs text-muted">{label}</span>
        <Icon size={17} strokeWidth={1.75} aria-hidden="true" className={tone} />
      </div>
      {value === null ? <Skeleton className="mt-2 h-7 w-20" /> : <p className="mt-1 text-2xl font-semibold text-ink tabular-nums">{value}</p>}
      {note && <p className={`mt-0.5 text-[11px] ${tone}`}>{note}</p>}
    </>
  )
  return onClick ? (
    <button type="button" onClick={onClick} className="focus-ring rounded-xl border border-line bg-white p-4 text-start transition-colors hover:border-gray-300">
      {body}
    </button>
  ) : (
    <div className="rounded-xl border border-line bg-white p-4">{body}</div>
  )
}

function FilterSelect({ label, value, onChange, children }: { label: string; value: string; onChange: (v: string) => void; children: React.ReactNode }) {
  return (
    <div className="min-w-36">
      <SelectField label={label} value={value} onChange={(e) => onChange(e.target.value)} className="!mt-1 h-9">
        {children}
      </SelectField>
    </div>
  )
}
