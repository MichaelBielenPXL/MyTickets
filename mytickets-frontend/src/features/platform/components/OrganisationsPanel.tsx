import { useState } from 'react'

import { ErrorNote, QueryResult } from '@/components'
import { t } from '@/lib/i18n'
import { dateOnly } from '@/utils/format'

import {
  type PlatformOrganisation,
  usePlatformOrganisations,
  useSuspendOrganisation,
  useUnsuspendOrganisation,
} from '../api/platform'
import { ReasonDialog } from './ReasonDialog'

/** Every organisation on MyTickets, with the way to suspend one (and lift it again). */
export function OrganisationsPanel() {
  const organisations = usePlatformOrganisations()
  const suspend = useSuspendOrganisation()
  const unsuspend = useUnsuspendOrganisation()
  const [suspending, setSuspending] = useState<PlatformOrganisation | null>(null)

  return (
    <section aria-label={t('Organisations')} className="stack">
      <ErrorNote error={unsuspend.error} />
      <QueryResult query={organisations}>
        {(list) => (
          <ul className="list">
            {list.map((organisation) => (
              <li key={organisation.id} className="panel spread">
                <div>
                  <strong>{organisation.name}</strong>
                  <p className="muted">
                    /{organisation.slug} ·{' '}
                    {t('Created on {date}', { date: dateOnly(organisation.createdAt) })}
                  </p>
                  <p className="muted">{organisation.owners.join(', ')}</p>
                  {organisation.suspendedAt &&
                    (organisation.pausedByOwner ? (
                      <p className="note">{t('Paused by its admins')}</p>
                    ) : (
                      <p className="note error">
                        {t('Suspended')}: {organisation.suspendedReason}
                      </p>
                    ))}
                </div>
                {organisation.suspendedAt ? (
                  <button
                    type="button"
                    className="btn"
                    onClick={() => unsuspend.mutate(organisation.id)}
                    disabled={unsuspend.isPending}
                  >
                    {t('Unsuspend')}
                  </button>
                ) : (
                  <button type="button" className="btn danger" onClick={() => setSuspending(organisation)}>
                    {t('Suspend')}
                  </button>
                )}
              </li>
            ))}
          </ul>
        )}
      </QueryResult>
      {suspending && (
        <ReasonDialog
          title={t('Suspend {name}?', { name: suspending.name })}
          label={t('Reason')}
          confirmLabel={t('Suspend')}
          busy={suspend.isPending}
          error={suspend.error}
          onCancel={() => {
            suspend.reset()
            setSuspending(null)
          }}
          onConfirm={(reason) =>
            suspend.mutate({ id: suspending.id, reason }, { onSuccess: () => setSuspending(null) })
          }
        />
      )}
    </section>
  )
}
