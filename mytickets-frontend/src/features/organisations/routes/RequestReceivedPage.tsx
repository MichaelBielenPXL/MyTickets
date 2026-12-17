import { Link } from 'react-router-dom'

import { QueryResult } from '@/components'
import { t } from '@/lib/i18n'

import { useMyOrganisationRequest } from '../api/requests'
import { OrganisationRequestStatus } from '../components/OrganisationRequestStatus'

/** Where someone lands after asking to start an organisation. */
export function RequestReceivedPage() {
  const request = useMyOrganisationRequest()

  return (
    <main className="narrow">
      <h1>{t('Request received')}</h1>
      <p className="lead">{t('Your account is ready. MyTickets will look at your organisation next.')}</p>
      <QueryResult query={request}>
        {(mine) => mine && <OrganisationRequestStatus request={mine} />}
      </QueryResult>
      <p>
        <Link to="/">{t('Browse organisations')}</Link>
      </p>
    </main>
  )
}
