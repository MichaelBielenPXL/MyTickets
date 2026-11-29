import { useId, useState } from 'react'

import { ConfirmDialog, ErrorNote } from '@/components'
import { t } from '@/lib/i18n'

import { usePauseOrganisation } from '../api/admin'

type PausePanelProps = {
  slug: string
  name: string
}

/**
 * Pausing closes the organisation to everyone but its admins; nothing is deleted. Pausing asks for the
 * organisation's name to be typed, as GitHub does.
 */
export function PausePanel({ slug, name }: PausePanelProps) {
  const [confirming, setConfirming] = useState(false)

  return (
    <section className="panel stack settings-form" aria-labelledby="pause-heading">
      <div>
        <h3 id="pause-heading" className="panel-title">
          {t('Pause organisation')}
        </h3>
        <p className="muted">
          {t(
            'Closes the organisation to guests, members and staff until you resume it. Nothing is deleted; only admins can resume it.',
          )}
        </p>
      </div>
      <div className="row">
        <button type="button" className="btn danger" onClick={() => setConfirming(true)}>
          {t('Pause organisation…')}
        </button>
      </div>
      {confirming && <PauseDialog slug={slug} name={name} onClose={() => setConfirming(false)} />}
    </section>
  )
}

type PauseDialogProps = {
  slug: string
  name: string
  onClose: () => void
}

/** Mounted only while open, so the typed name starts empty every time. */
function PauseDialog({ slug, name, onClose }: PauseDialogProps) {
  const pause = usePauseOrganisation(slug)
  const [typed, setTyped] = useState('')
  const fieldId = useId()
  const matches = typed.trim() === name

  return (
    <ConfirmDialog
      open
      destructive
      title={t('Pause {name}?', { name })}
      message={t('Nobody can use the organisation until an admin resumes it.')}
      confirmLabel={t('Pause organisation')}
      busy={pause.isPending}
      confirmDisabled={!matches}
      onConfirm={() => pause.mutate(typed.trim(), { onSuccess: onClose })}
      onCancel={onClose}
    >
      <label htmlFor={fieldId}>{t('Type {name} to confirm', { name })}</label>
      <input
        id={fieldId}
        value={typed}
        onChange={(event) => setTyped(event.target.value)}
        autoComplete="off"
        spellCheck={false}
        data-autofocus
      />
      <ErrorNote error={pause.error} />
    </ConfirmDialog>
  )
}
