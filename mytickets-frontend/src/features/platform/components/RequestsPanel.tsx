import { useState } from 'react'

import { ErrorNote, QueryResult } from '@/components'
import { t } from '@/lib/i18n'

import { type PlatformRequest, useApproveRequest, useDenyRequest, usePlatformRequests } from '../api/platform'
import { ReasonDialog } from './ReasonDialog'
import { RequestRow } from './RequestRow'

/** Requests to start an organisation: the ones waiting for an answer, then the ones already answered. */
export function RequestsPanel() {
  const pending = usePlatformRequests('Pending')
  const decided = usePlatformRequests('Decided')
  const approve = useApproveRequest()
  const deny = useDenyRequest()
  const [denying, setDenying] = useState<PlatformRequest | null>(null)

  return (
    <section aria-label={t('Requests')} className="stack">
      <ErrorNote error={approve.error} />
      <QueryResult query={pending}>
        {(requests) =>
          requests.length === 0 ? (
            <p className="muted">{t('No requests waiting.')}</p>
          ) : (
            <ul className="list">
              {requests.map((request) => (
                <RequestRow
                  key={request.id}
                  request={request}
                  busy={approve.isPending}
                  onApprove={(r) => approve.mutate(r.id)}
                  onDeny={setDenying}
                />
              ))}
            </ul>
          )
        }
      </QueryResult>
      <h2>{t('Answered')}</h2>
      <QueryResult query={decided}>
        {(requests) => (
          <ul className="list">
            {requests.map((request) => (
              <RequestRow key={request.id} request={request} busy onApprove={() => {}} onDeny={() => {}} />
            ))}
          </ul>
        )}
      </QueryResult>
      {denying && (
        <ReasonDialog
          title={t('Deny {name}?', { name: denying.organisationName })}
          label={t('Reason (they will read this)')}
          confirmLabel={t('Deny')}
          busy={deny.isPending}
          error={deny.error}
          onCancel={() => {
            deny.reset()
            setDenying(null)
          }}
          onConfirm={(reason) =>
            deny.mutate({ id: denying.id, reason }, { onSuccess: () => setDenying(null) })
          }
        />
      )}
    </section>
  )
}
