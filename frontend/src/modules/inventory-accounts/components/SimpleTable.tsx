// A clickable list of documents (number, date, party, amounts, status) and skeleton rows for tables while loading.
import { Skeleton } from '@/shared/ui'
import { tdClass, thClass } from './format'

export function SimpleTable({ head, rows, loading, empty, endColumns = [] }: {
  head: string[]
  rows: { key: string; onOpen: () => void; cells: React.ReactNode[] }[]
  loading: boolean
  empty: string | null
  endColumns?: number[]
}) {
  return (
    <div className="relative overflow-x-auto rounded-xl border border-line bg-white">
      <table className="w-full min-w-[600px] text-[13px]">
        <thead className="border-b border-line bg-gray-50/60">
          <tr>
            {head.map((h, i) => (
              <th key={h} scope="col" className={`${thClass} ${endColumns.includes(i) ? 'text-end' : ''}`}>{h}</th>
            ))}
          </tr>
        </thead>
        <tbody className="divide-y divide-line">
          {loading && <SkeletonRows cols={head.length} />}
          {empty && (
            <tr>
              <td colSpan={head.length} className="px-3 py-8 text-center text-xs text-muted">{empty}</td>
            </tr>
          )}
          {rows.map((r) => (
            <tr
              key={r.key}
              tabIndex={0}
              className="focus-ring cursor-pointer hover:bg-gray-50/60"
              onClick={r.onOpen}
              onKeyDown={(e) => e.key === 'Enter' && r.onOpen()}
            >
              {r.cells.map((c, i) => (
                <td key={i} className={`${tdClass} ${i === 0 ? 'font-medium text-ink' : ''} ${endColumns.includes(i) ? 'text-end tabular-nums' : ''}`} dir={i === 0 ? 'ltr' : undefined}>
                  {c}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

export function SkeletonRows({ cols }: { cols: number }) {
  return (
    <>
      {[0, 1, 2].map((i) => (
        <tr key={i}>
          <td colSpan={cols} className="px-3 py-3"><Skeleton className="h-5 w-2/3" /></td>
        </tr>
      ))}
    </>
  )
}
