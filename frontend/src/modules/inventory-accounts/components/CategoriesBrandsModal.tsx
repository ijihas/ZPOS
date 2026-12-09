// Categories (with an Arabic name) and brands: add, rename, delete when no item uses them.
import { Check, Pencil, Plus, Trash2, X } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { errorMessage } from '@/shared/forms'
import { Button, IconButton, Modal, Skeleton, useToast } from '@/shared/ui'
import { useBrands, useCategories, useDeleteMaster, useSaveMaster } from '../api'

export function CategoriesBrandsModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { t } = useTranslation('inventory')
  const [tab, setTab] = useState<'categories' | 'brands'>('categories')
  return (
    <Modal open={open} size="lg" title={t('masters.title')} onClose={onClose}>
      <div className="text-ink">
        <div role="tablist" className="mb-4 flex gap-1 rounded-lg bg-gray-100 p-1">
          {(['categories', 'brands'] as const).map((k) => (
            <button
              key={k}
              type="button"
              role="tab"
              aria-selected={tab === k}
              onClick={() => setTab(k)}
              className={`focus-ring h-8 flex-1 rounded-md text-[13px] font-medium ${tab === k ? 'bg-white text-ink shadow-sm' : 'text-muted'}`}
            >
              {t(`masters.${k}`)}
            </button>
          ))}
        </div>
        <MasterList kind={tab} />
      </div>
    </Modal>
  )
}

function MasterList({ kind }: { kind: 'categories' | 'brands' }) {
  const { t } = useTranslation('inventory')
  const toast = useToast()
  const categories = useCategories()
  const brands = useBrands()
  const list = kind === 'categories' ? categories : brands
  // One row shape for both lists (brands have no Arabic name).
  const rows: { id: string; name: string; nameAr: string | null; itemCount: number }[] | undefined =
    kind === 'categories' ? categories.data : brands.data?.map((b) => ({ ...b, nameAr: null }))
  const save = useSaveMaster(kind)
  const remove = useDeleteMaster(kind)
  const [name, setName] = useState('')
  const [nameAr, setNameAr] = useState('')
  const [editing, setEditing] = useState<{ id: string; name: string; nameAr: string } | null>(null)

  const onError = (error: unknown) => toast.error(errorMessage(t, error))
  const add = (e: React.FormEvent) => {
    e.preventDefault()
    if (!name.trim()) return
    save.mutate({ name, nameAr: kind === 'categories' ? nameAr : undefined }, { onSuccess: () => (setName(''), setNameAr('')), onError })
  }

  return (
    <div className="space-y-3">
      <form onSubmit={add} className="flex flex-col gap-2 sm:flex-row">
        <input
          value={name}
          onChange={(e) => setName(e.target.value)}
          placeholder={t(`masters.${kind}Name`)}
          aria-label={t(`masters.${kind}Name`)}
          maxLength={100}
          className="focus-ring h-9 flex-1 rounded-lg border border-line px-3 text-[13px]"
        />
        {kind === 'categories' && (
          <input
            value={nameAr}
            onChange={(e) => setNameAr(e.target.value)}
            placeholder={t('masters.nameAr')}
            aria-label={t('masters.nameAr')}
            dir="rtl"
            maxLength={100}
            className="focus-ring h-9 flex-1 rounded-lg border border-line px-3 text-[13px]"
          />
        )}
        <Button type="submit" disabled={!name.trim() || save.isPending}>
          <Plus size={15} strokeWidth={2} aria-hidden="true" />
          {t('masters.add')}
        </Button>
      </form>
      <ul className="max-h-[45vh] divide-y divide-line overflow-y-auto rounded-lg border border-line">
        {list.isPending && <li className="p-3"><Skeleton className="h-5 w-1/2" /></li>}
        {rows?.length === 0 && <li className="p-4 text-center text-xs text-muted">{t(`masters.${kind}Empty`)}</li>}
        {rows?.map((row) => {
          const ar = row.nameAr
          const isEditing = editing?.id === row.id
          return (
            <li key={row.id} className="flex items-center gap-2 px-3 py-2">
              {isEditing ? (
                <>
                  <input
                    value={editing.name}
                    onChange={(e) => setEditing({ ...editing, name: e.target.value })}
                    aria-label={t(`masters.${kind}Name`)}
                    className="focus-ring h-8 flex-1 rounded-md border border-line px-2 text-[13px]"
                    autoFocus
                  />
                  {kind === 'categories' && (
                    <input
                      value={editing.nameAr}
                      onChange={(e) => setEditing({ ...editing, nameAr: e.target.value })}
                      aria-label={t('masters.nameAr')}
                      dir="rtl"
                      className="focus-ring h-8 flex-1 rounded-md border border-line px-2 text-[13px]"
                    />
                  )}
                  <IconButton
                    label={t('actions.save', { ns: 'common' })}
                    onClick={() => save.mutate({ id: row.id, name: editing.name, nameAr: editing.nameAr || undefined }, { onSuccess: () => setEditing(null), onError })}
                  >
                    <Check size={15} strokeWidth={2} />
                  </IconButton>
                  <IconButton label={t('actions.cancel', { ns: 'common' })} onClick={() => setEditing(null)}>
                    <X size={15} strokeWidth={2} />
                  </IconButton>
                </>
              ) : (
                <>
                  <span className="min-w-0 flex-1 text-[13px]">
                    {row.name}
                    {ar && <span className="ms-2 text-xs text-muted" dir="rtl">{ar}</span>}
                  </span>
                  <span className="text-[11px] text-muted">{t('masters.itemCount', { count: row.itemCount })}</span>
                  <IconButton label={t('masters.rename', { name: row.name })} onClick={() => setEditing({ id: row.id, name: row.name, nameAr: ar ?? '' })}>
                    <Pencil size={14} strokeWidth={1.75} />
                  </IconButton>
                  <IconButton
                    label={t('masters.delete', { name: row.name })}
                    disabled={row.itemCount > 0 || remove.isPending}
                    title={row.itemCount > 0 ? t('masters.inUse') : undefined}
                    onClick={() => remove.mutate(row.id, { onError })}
                    className="hover:text-red-600"
                  >
                    <Trash2 size={14} strokeWidth={1.75} />
                  </IconButton>
                </>
              )}
            </li>
          )
        })}
      </ul>
    </div>
  )
}
