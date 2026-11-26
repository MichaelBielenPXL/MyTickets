import { useState } from 'react'

import { ConfirmDialog, ErrorNote } from '@/components'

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
  const [reason, setReason] = useState('')

  return (
    <ConfirmDialog
      open
      destructive
      title={title}
      confirmLabel={confirmLabel}
      busy={busy}
      confirmDisabled={!reason.trim()}
      onConfirm={() => onConfirm(reason.trim())}
      onCancel={onCancel}
    >
      <label className="field">
        <span>{label}</span>
        <textarea
          data-autofocus
          value={reason}
          rows={3}
          onChange={(event) => setReason(event.target.value)}
        />
      </label>
      <ErrorNote error={error} />
    </ConfirmDialog>
  )
}
