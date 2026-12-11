// Standard heading + note used by placeholder pages until real screens are built.
type Props = { title: string; note: string }

export function PagePlaceholder({ title, note }: Props) {
  return (
    <div className="p-1">
      <h1 className="text-2xl font-semibold text-slate-900">{title}</h1>
      <p className="mt-2 text-sm text-slate-500">{note}</p>
    </div>
  )
}
