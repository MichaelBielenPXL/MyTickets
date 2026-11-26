import { Link } from 'react-router-dom'

import type { OrganisationRequest } from '@/features/auth'
import { Trans, t } from '@/lib/i18n'

type OrganisationRequestStatusProps = {
  request: OrganisationRequest
  /** Denied requests can be sent again; this opens the form for it. */
  onRequestAgain?: () => void
}

/** Where someone's request to start an organisation stands: waiting, denied (and why) or approved. */
export function OrganisationRequestStatus({ request, onRequestAgain }: OrganisationRequestStatusProps) {
  const name = <strong>{request.organisationName}</strong>

  if (request.status === 'Approved') {
    return (
      <section className="panel request-status approved" role="status">
        <strong>{t('Your organisation is ready')}</strong>
        <p className="muted">
          <Trans text="{name} has been approved. You can set it up now." values={{ name }} />
        </p>
        {request.organisationSlug && (
          <Link className="btn primary" to={`/${request.organisationSlug}/admin`}>
            {t('Open {name}', { name: request.organisationName })}
          </Link>
        )}
      </section>
    )
  }

  if (request.status === 'Denied') {
    return (
      <section className="panel request-status" role="status">
        <strong>{t('Your request was not approved')}</strong>
        <p className="muted">
          <Trans text="MyTickets could not approve {name}." values={{ name }} />
        </p>
        {request.decisionReason && <p>{request.decisionReason}</p>}
        {onRequestAgain && (
          <button type="button" className="btn" onClick={onRequestAgain}>
            {t('Send a new request')}
          </button>
        )}
      </section>
    )
  }

  return (
    <section className="panel request-status" role="status">
      <strong>{t('Request received')}</strong>
      <p className="muted">
        <Trans
          text="We are looking at {name}. You will get an email as soon as we have decided."
          values={{ name }}
        />
      </p>
    </section>
  )
}
