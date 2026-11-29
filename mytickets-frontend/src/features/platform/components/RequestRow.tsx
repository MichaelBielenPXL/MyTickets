import { Trans, t } from '@/lib/i18n'
import { dateOnly } from '@/utils/format'

import type { PlatformRequest } from '../api/platform'

type RequestRowProps = {
  request: PlatformRequest
  busy: boolean
  onApprove: (request: PlatformRequest) => void
  onDeny: (request: PlatformRequest) => void
}

/** One request to start an organisation: who asks, what they said, and (while pending) the way to answer. */
export function RequestRow({ request, busy, onApprove, onDeny }: RequestRowProps) {
  const { requester } = request
  return (
    <li className="panel stack">
      <div className="spread">
        <div>
          <strong>{request.organisationName}</strong>
          <p className="muted">
            {requester.name} · {requester.email}
          </p>
          <p className="muted">{t('Requested on {date}', { date: dateOnly(request.createdAt) })}</p>
        </div>
        {request.status === 'Pending' ? (
          <div className="row">
            <button type="button" className="btn danger" onClick={() => onDeny(request)} disabled={busy}>
              {t('Deny')}
            </button>
            <button type="button" className="btn primary" onClick={() => onApprove(request)} disabled={busy}>
              {t('Approve')}
            </button>
          </div>
        ) : (
          <span className="muted">{request.status === 'Approved' ? t('Approved') : t('Denied')}</span>
        )}
      </div>
      {request.kind && <p>{request.kind}</p>}
      {request.expectedEventsPerYear != null && (
        <p className="muted">
          <Trans text="About {count} events a year" values={{ count: request.expectedEventsPerYear }} />
        </p>
      )}
      {request.message && <p>{request.message}</p>}
      {request.decisionReason && <p className="muted">{request.decisionReason}</p>}
    </li>
  )
}
