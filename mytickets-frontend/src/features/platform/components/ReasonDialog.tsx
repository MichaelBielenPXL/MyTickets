import { useEffect, useId, useState } from 'react'
import { createPortal } from 'react-dom'

import { ErrorNote } from '@/components'
import { t } from '@/lib/i18n'

type ReasonDialogProps = {
  title: string
  label: string
  confirmLabel: string
  busy?: boolean
  error?: unknown
  onConfirm: (reason: string) => void
  onCancel: () => void
}

/** Asks for a reason before a decision that the person it affects will read. The confirm button waits for one. */
export function ReasonDialog({
  title,
  label,
  confirmLabel,
  busy,
  error,
  onConfirm,
  onCancel,
}: ReasonDialogProps) {
  const titleId = useId()
  const [reason, setReason] = useState('')

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (event.key === 'Escape') onCancel()
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [onCancel])

  return createPortal(
    <div className="confirm-backdrop" onClick={() => !busy && onCancel()}>
      <form
        className="confirm-dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        onClick={(event) => event.stopPropagation()}
        onSubmit={(event) => {
          event.preventDefault()
          if (reason.trim()) onConfirm(reason.trim())
        }}
      >
        <div className="confirm-dialog-text">
          <h2 id={titleId}>{title}</h2>
          <label className="field">
            <span>{label}</span>
            <textarea value={reason} onChange={(event) => setReason(event.target.value)} rows={3} autoFocus />
          </label>
          <ErrorNote error={error} />
        </div>
        <div className="confirm-dialog-actions">
          <button type="button" onClick={onCancel} disabled={busy}>
            {t('Cancel')}
          </button>
          <button type="submit" className="destructive" disabled={busy || !reason.trim()}>
            {busy ? t('One moment…') : confirmLabel}
          </button>
        </div>
      </form>
    </div>,
    document.body,
  )
}
