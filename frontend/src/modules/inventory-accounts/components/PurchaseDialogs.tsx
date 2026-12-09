// Purchase dialogs from Figma: "Post Purchase Invoice?" (review + confirm), "Possible Duplicate Invoice", "Unable to
// Post Invoice" (every problem at once), "… · Posted", "Import from Purchase Order" and "Import / Upload Documents".
import { AlertTriangle, CheckCircle2, FileText, Paperclip, Trash2, Upload, XCircle } from 'lucide-react'
import { useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { errorMessage } from '@/shared/forms'
import { Button, IconButton, Modal, Skeleton, Spinner, useToast } from '@/shared/ui'
import { downloadFile, openOrderLines, useAttachmentMutations, useAttachments, usePurchaseOrders, type DuplicateInvoice, type OrderLineForImport } from '../api'
import { useFormat } from './format'

type Fact = { label: string; value: string }

export function PostConfirmDialog({ open, facts, busy, onConfirm, onClose, title, body }: {
  open: boolean
  facts: Fact[]
  busy: boolean
  onConfirm: () => void
  onClose: () => void
  title: string
  body: string
}) {
  const { t } = useTranslation('inventory')
  const [reviewed, setReviewed] = useState(false)
  return (
    <Modal
      open={open}
      title={title}
      onClose={busy ? () => undefined : () => (setReviewed(false), onClose())}
      footer={
        <>
          <Button variant="outline" onClick={() => (setReviewed(false), onClose())} disabled={busy}>
            {t('actions.cancel', { ns: 'common' })}
          </Button>
          <Button onClick={onConfirm} disabled={!reviewed || busy}>
            {busy && <Spinner />}
            {t('post.confirm')}
          </Button>
        </>
      }
    >
      <p>{body}</p>
      <dl className="mt-4 grid grid-cols-2 gap-x-4 gap-y-2 rounded-lg bg-gray-50 p-3 text-[13px]">
        {facts.map((f) => (
          <div key={f.label}>
            <dt className="text-[11px] text-muted">{f.label}</dt>
            <dd className="font-medium text-ink">{f.value}</dd>
          </div>
        ))}
      </dl>
      <label className="mt-4 flex cursor-pointer items-start gap-2 text-[13px] text-ink">
        <input type="checkbox" checked={reviewed} onChange={(e) => setReviewed(e.target.checked)} className="mt-0.5 size-4 accent-brand-600" />
        {t('post.reviewed')}
      </label>
    </Modal>
  )
}

export function DuplicateDialog({ duplicate, supplierName, number, busy, onPostAnyway, onClose }: {
  duplicate: DuplicateInvoice | null
  supplierName: string
  number: string
  busy: boolean
  onPostAnyway: () => void
  onClose: () => void
}) {
  const { t } = useTranslation('inventory')
  const f = useFormat()
  return (
    <Modal
      open={!!duplicate}
      title={t('post.duplicateTitle')}
      onClose={onClose}
      footer={
        <>
          <Button variant="outline" onClick={onClose} disabled={busy}>
            {t('post.reviewInvoice')}
          </Button>
          <Button onClick={onPostAnyway} disabled={busy} className="bg-amber-600 hover:bg-amber-700">
            {busy && <Spinner />}
            {t('post.postAnyway')}
          </Button>
        </>
      }
    >
      <p className="flex gap-2">
        <AlertTriangle size={16} strokeWidth={2} aria-hidden="true" className="mt-0.5 shrink-0 text-amber-600" />
        {t('post.duplicateBody', { number, supplier: supplierName })}
      </p>
      {duplicate && (
        <dl className="mt-3 grid grid-cols-2 gap-x-4 gap-y-2 rounded-lg bg-amber-50/60 p-3 text-[13px]">
          <Item label={t('post.purchaseInvoice')} value={duplicate.number} />
          <Item label={t('post.invoiceDate')} value={f.date(duplicate.date)} />
          <Item label={t('post.amount')} value={f.money(duplicate.grandTotal)} />
          <Item label={t('post.status')} value={t(`status.${duplicate.status}`)} />
        </dl>
      )}
    </Modal>
  )
}

export function UnableToPostDialog({ problems, onClose }: { problems: string[]; onClose: () => void }) {
  const { t } = useTranslation('inventory')
  return (
    <Modal open={problems.length > 0} title={t('post.unableTitle')} onClose={onClose} footer={<Button onClick={onClose}>{t('post.fixIt')}</Button>}>
      <p>{t('post.unableBody')}</p>
      <ul className="mt-3 space-y-1.5">
        {problems.map((p) => (
          <li key={p} className="flex gap-2 text-[13px] text-red-700">
            <XCircle size={15} strokeWidth={2} aria-hidden="true" className="mt-0.5 shrink-0" />
            {p}
          </li>
        ))}
      </ul>
    </Modal>
  )
}

export function PostedDialog({ open, title, facts, note, onClose, actions, message }: { open: boolean; title: string; facts: Fact[]; note: string; onClose: () => void; actions?: React.ReactNode; message?: string }) {
  const { t } = useTranslation('inventory')
  return (
    <Modal open={open} title={title} onClose={onClose} footer={actions ?? <Button onClick={onClose}>{t('post.done')}</Button>}>
      <p className="flex items-center gap-2 font-medium text-emerald-700">
        <CheckCircle2 size={16} strokeWidth={2} aria-hidden="true" />
        {message ?? t('post.postedOk')}
      </p>
      <dl className="mt-3 grid grid-cols-2 gap-x-4 gap-y-2 rounded-lg bg-gray-50 p-3 text-[13px]">
        {facts.map((f) => (
          <Item key={f.label} label={f.label} value={f.value} />
        ))}
      </dl>
      <p className="mt-3 text-xs text-muted">{note}</p>
    </Modal>
  )
}

function Item({ label, value }: Fact) {
  return (
    <div>
      <dt className="text-[11px] text-muted">{label}</dt>
      <dd className="font-medium text-ink">{value}</dd>
    </div>
  )
}

/** Open orders of the supplier; picking one returns its open lines (only what is still to be received). */
export function ImportOrderModal({ open, supplierId, onClose, onImport }: {
  open: boolean
  supplierId: string | null
  onClose: () => void
  onImport: (orderId: string, lines: OrderLineForImport[]) => void
}) {
  const { t } = useTranslation('inventory')
  const toast = useToast()
  const f = useFormat()
  const orders = usePurchaseOrders({ supplierId: supplierId ?? undefined, openOnly: true }, open && !!supplierId)
  const [loading, setLoading] = useState<string | null>(null)

  const pick = async (id: string) => {
    setLoading(id)
    try {
      onImport(id, await openOrderLines(id))
      onClose()
    } catch (e) {
      toast.error(errorMessage(t, e))
    } finally {
      setLoading(null)
    }
  }

  return (
    <Modal open={open} size="lg" title={t('import.title')} onClose={onClose}>
      <div className="space-y-3 text-ink">
        {orders.isPending && [0, 1].map((i) => <Skeleton key={i} className="h-14 rounded-lg" />)}
        {orders.data?.length === 0 && <p className="rounded-lg bg-gray-50 px-4 py-6 text-center text-xs text-muted">{t('import.none')}</p>}
        <ul className="space-y-2">
          {orders.data?.map((o) => (
            <li key={o.id}>
              <button
                type="button"
                onClick={() => void pick(o.id)}
                disabled={!!loading}
                className="focus-ring flex w-full items-center justify-between gap-3 rounded-lg bg-gray-50 px-4 py-3 text-start hover:bg-brand-50/60"
              >
                <span>
                  <span className="block text-[13px] font-semibold" dir="ltr">{o.number}</span>
                  <span className="text-xs text-muted">
                    {o.supplierName} · {f.date(o.date)} · {t('import.items', { count: o.lineCount })} · {f.money(o.grandTotal)}
                  </span>
                </span>
                {loading === o.id ? <Spinner /> : <span className="text-xs text-brand-700">{t('import.openQty', { qty: f.qty(o.openQuantity) })}</span>}
              </button>
            </li>
          ))}
        </ul>
        <p className="text-xs text-muted">{t('import.note')}</p>
      </div>
    </Modal>
  )
}

/** Attachments of a saved document: upload (PDF, images, Excel, CSV up to 5 MB), download, remove. */
export function AttachmentsPanel({ documentType, documentId, readOnly }: { documentType: string; documentId: string | undefined; readOnly?: boolean }) {
  const { t } = useTranslation('inventory')
  const toast = useToast()
  const input = useRef<HTMLInputElement>(null)
  const list = useAttachments(documentType, documentId)
  const { upload, remove } = useAttachmentMutations(documentType, documentId)
  const [dragging, setDragging] = useState(false)

  const send = (files: FileList | null) => {
    for (const file of Array.from(files ?? [])) {
      if (file.size > 5 * 1024 * 1024) {
        toast.error(t('attachments.tooLarge', { name: file.name }))
        continue
      }
      upload.mutate(file, { onError: (e) => toast.error(`${file.name}: ${errorMessage(t, e)}`) })
    }
  }

  if (!documentId) return <p className="text-xs text-muted">{t('attachments.saveFirst')}</p>

  return (
    <div className="space-y-3">
      {!readOnly && (
        <div
          onDragOver={(e) => (e.preventDefault(), setDragging(true))}
          onDragLeave={() => setDragging(false)}
          onDrop={(e) => {
            e.preventDefault()
            setDragging(false)
            send(e.dataTransfer.files)
          }}
          className={`flex flex-col items-center gap-1 rounded-lg border border-dashed px-4 py-5 text-center text-xs ${dragging ? 'border-brand-500 bg-brand-50' : 'border-gray-300 bg-gray-50'}`}
        >
          <Upload size={18} strokeWidth={1.75} aria-hidden="true" className="text-muted" />
          <span>
            {t('attachments.drop')}{' '}
            <button type="button" onClick={() => input.current?.click()} className="focus-ring rounded font-medium text-brand-600 hover:text-brand-700">
              {t('attachments.browse')}
            </button>
          </span>
          <span className="text-[11px] text-muted">{t('attachments.kinds')}</span>
          <input
            ref={input}
            type="file"
            multiple
            accept=".pdf,.png,.jpg,.jpeg,.webp,.xlsx,.csv"
            className="sr-only"
            tabIndex={-1}
            aria-hidden="true"
            onChange={(e) => (send(e.target.files), (e.target.value = ''))}
          />
          {upload.isPending && <Spinner />}
        </div>
      )}
      <ul className="divide-y divide-line rounded-lg border border-line">
        {list.data?.length === 0 && <li className="px-3 py-3 text-xs text-muted">{t('attachments.none')}</li>}
        {list.data?.map((a) => (
          <li key={a.id} className="flex items-center gap-2 px-3 py-2 text-[13px]">
            {a.contentType === 'application/pdf' ? <FileText size={15} aria-hidden="true" className="text-muted" /> : <Paperclip size={15} aria-hidden="true" className="text-muted" />}
            <button
              type="button"
              onClick={() => downloadFile(`/inventory/attachments/${a.id}`, a.fileName).catch((e) => toast.error(errorMessage(t, e)))}
              className="focus-ring min-w-0 flex-1 truncate rounded text-start text-brand-700 hover:underline"
            >
              {a.fileName}
            </button>
            <span className="text-[11px] text-muted">{Math.max(1, Math.round(a.size / 1024))} KB</span>
            {!readOnly && (
              <IconButton label={t('attachments.remove', { name: a.fileName })} onClick={() => remove.mutate(a.id)} className="hover:text-red-600">
                <Trash2 size={14} strokeWidth={1.75} />
              </IconButton>
            )}
          </li>
        ))}
      </ul>
    </div>
  )
}
