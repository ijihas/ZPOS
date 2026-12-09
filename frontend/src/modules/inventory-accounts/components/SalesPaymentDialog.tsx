// Take payment when posting a sales invoice: one or more payment methods (split), a reference where the method asks for
// one, the change to return on cash, and whatever is left unpaid charged to the customer's account (saved customers
// only; the server checks the credit limit). Credit is not a payment method here: the unpaid rest is the credit.
import { Plus, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { usePaymentMethods } from '@/core/settings/companySettingsApi'
import { Button, IconButton, Modal, Spinner } from '@/shared/ui'
import { useFormat } from './format'

export type PaymentDraft = { key: number; methodId: string; amount: string; reference: string }
export type PaymentInput = { paymentMethodId: string; amount: number; reference?: string }

const r2 = (v: number) => Math.round((v + Number.EPSILON) * 100) / 100

export function SalesPaymentDialog({ open, total, customerName, walkIn, busy, onClose, onPost }: {
  open: boolean
  total: number
  customerName: string
  walkIn: boolean
  busy: boolean
  onClose: () => void
  onPost: (payments: PaymentInput[]) => void
}) {
  const { t } = useTranslation('inventory')
  const f = useFormat()
  const methods = usePaymentMethods()
  const usable = (methods.data ?? []).filter((m) => m.isActive && m.kind !== 'Credit').sort((a, b) => a.sortOrder - b.sortOrder)
  // Null until the cashier changes something: the whole amount on the first method.
  const [edited, setRows] = useState<PaymentDraft[] | null>(null)
  const rows = edited ?? (usable[0] ? [{ key: 1, methodId: usable[0].id, amount: String(total), reference: '' }] : [])

  const update = (key: number, change: Partial<PaymentDraft>) => setRows(rows.map((r) => (r.key === key ? { ...r, ...change } : r)))
  const paid = r2(rows.reduce((s, r) => s + Number(r.amount || 0), 0))
  const cashPaid = r2(rows.filter((r) => usable.find((m) => m.id === r.methodId)?.kind === 'Cash').reduce((s, r) => s + Number(r.amount || 0), 0))
  // Cash handed over beyond the bill comes back as change; the invoice records only what it needs.
  const change = paid > total ? Math.min(r2(paid - total), cashPaid) : 0
  const overpaid = r2(paid - change - total) > 0
  const remaining = Math.max(0, r2(total - paid))
  const walkInShort = walkIn && remaining > 0

  const submit = () => {
    let excess = change
    const payments: PaymentInput[] = []
    // Change is taken off the cash rows (last first) so the recorded payments add up to the bill.
    for (const r of [...rows].reverse()) {
      let amount = Number(r.amount || 0)
      if (excess > 0 && usable.find((m) => m.id === r.methodId)?.kind === 'Cash') {
        const cut = Math.min(excess, amount)
        amount = r2(amount - cut)
        excess = r2(excess - cut)
      }
      if (amount > 0) payments.unshift({ paymentMethodId: r.methodId, amount, reference: r.reference.trim() || undefined })
    }
    onPost(payments)
  }

  return (
    <Modal
      open={open}
      title={t('payment.title')}
      onClose={onClose}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>{t('actions.cancel', { ns: 'common' })}</Button>
          <Button onClick={submit} disabled={busy || overpaid || walkInShort}>
            {busy && <Spinner />}
            {t('payment.post')}
          </Button>
        </>
      }
    >
      <div className="space-y-4 text-ink">
        <div className="flex items-baseline justify-between rounded-lg bg-gray-50 px-4 py-3">
          <span className="text-[13px] text-muted">{t('payment.amountDue')}</span>
          <span className="text-xl font-bold tabular-nums" dir="ltr">{f.money(total)}</span>
        </div>
        <ul className="space-y-2">
          {rows.map((r) => {
            const method = usable.find((m) => m.id === r.methodId)
            return (
              <li key={r.key} className="grid grid-cols-[1fr_120px_auto] items-start gap-2">
                <div className="space-y-1.5">
                  <select
                    value={r.methodId}
                    onChange={(e) => update(r.key, { methodId: e.target.value })}
                    aria-label={t('payment.method')}
                    className="focus-ring h-9 w-full rounded-lg border border-line bg-white px-2 text-[13px]"
                  >
                    {usable.map((m) => (
                      <option key={m.id} value={m.id}>{m.name}</option>
                    ))}
                  </select>
                  {method?.asksForReference && (
                    <input
                      value={r.reference}
                      onChange={(e) => update(r.key, { reference: e.target.value })}
                      placeholder={t('payment.reference')}
                      aria-label={t('payment.reference')}
                      maxLength={100}
                      dir="ltr"
                      className="focus-ring h-9 w-full rounded-lg border border-line px-3 text-[13px]"
                    />
                  )}
                </div>
                <input
                  type="number"
                  inputMode="decimal"
                  min="0"
                  step="any"
                  dir="ltr"
                  value={r.amount}
                  onChange={(e) => update(r.key, { amount: e.target.value })}
                  aria-label={t('payment.amountOf', { method: method?.name ?? '' })}
                  className="focus-ring h-9 w-full rounded-lg border border-line px-3 text-end text-[13px] tabular-nums"
                />
                <IconButton label={t('payment.remove')} disabled={rows.length === 1} onClick={() => setRows(rows.filter((x) => x.key !== r.key))} className="hover:text-red-600">
                  <Trash2 size={15} strokeWidth={1.75} />
                </IconButton>
              </li>
            )
          })}
        </ul>
        {usable.length > 0 && (
          <Button
            size="sm"
            variant="outline"
            onClick={() => setRows([...rows, { key: Math.max(0, ...rows.map((r) => r.key)) + 1, methodId: usable[0].id, amount: remaining ? String(remaining) : '', reference: '' }])}
          >
            <Plus size={14} strokeWidth={2} aria-hidden="true" />
            {t('payment.split')}
          </Button>
        )}
        {methods.isSuccess && usable.length === 0 && <p className="text-xs text-amber-700">{t('payment.noMethods')}</p>}
        <dl className="space-y-1.5 border-t border-line pt-3 text-[13px]">
          <div className="flex justify-between text-muted"><dt>{t('payment.paid')}</dt><dd className="tabular-nums" dir="ltr">{f.money(paid)}</dd></div>
          {change > 0 && <div className="flex justify-between font-semibold text-emerald-700"><dt>{t('payment.change')}</dt><dd className="tabular-nums" dir="ltr">{f.money(change)}</dd></div>}
          {remaining > 0 && (
            <div className="flex justify-between font-semibold text-ink">
              <dt>{walkIn ? t('payment.remaining') : t('payment.onAccount', { name: customerName })}</dt>
              <dd className="tabular-nums" dir="ltr">{f.money(remaining)}</dd>
            </div>
          )}
        </dl>
        {walkInShort && <p role="alert" className="rounded-lg bg-amber-50 px-3 py-2 text-xs text-amber-800">{t('payment.walkInMustPay')}</p>}
        {overpaid && <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-xs text-red-700">{t('payment.overpaid')}</p>}
      </div>
    </Modal>
  )
}
