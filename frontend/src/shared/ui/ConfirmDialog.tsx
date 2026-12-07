// Confirmation dialog for destructive or important actions (delete branch, deactivate staff, ...).
import { useTranslation } from 'react-i18next'
import { Button } from './Button'
import { Spinner } from './Layout'
import { Modal } from './Modal'

type Props = {
  open: boolean
  title: string
  body: string
  confirmLabel: string
  onConfirm: () => void
  onClose: () => void
  busy?: boolean
  danger?: boolean
}

export function ConfirmDialog({ open, title, body, confirmLabel, onConfirm, onClose, busy, danger }: Props) {
  const { t } = useTranslation('common')
  return (
    <Modal
      open={open}
      title={title}
      onClose={busy ? () => undefined : onClose}
      footer={
        <>
          <Button variant="outline" onClick={onClose} disabled={busy}>
            {t('actions.cancel')}
          </Button>
          <Button onClick={onConfirm} disabled={busy} className={danger ? 'bg-red-600 hover:bg-red-700 disabled:bg-red-300' : ''}>
            {busy && <Spinner />}
            {confirmLabel}
          </Button>
        </>
      }
    >
      <p>{body}</p>
    </Modal>
  )
}
