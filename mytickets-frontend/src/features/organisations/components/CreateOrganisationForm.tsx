import { type FormEvent, useState } from 'react'

import { ErrorNote, Field } from '@/components'
import { t } from '@/lib/i18n'

import { useRequestOrganisation } from '../api/requests'
import { type RequestFieldValues, emptyRequestFields, requestDetails } from '../utils/request-fields'
import { OrganisationRequestFields } from './OrganisationRequestFields'

type CreateOrganisationFormProps = {
  /** Closes the form, whether it was sent or given up on. */
  onClose: () => void
}

/** Asks MyTickets to start an organisation. Staff approve it; until then there is only the request. */
export function CreateOrganisationForm({ onClose }: CreateOrganisationFormProps) {
  const [name, setName] = useState('')
  const [fields, setFields] = useState<RequestFieldValues>(emptyRequestFields)
  const request = useRequestOrganisation()

  function submit(event: FormEvent) {
    event.preventDefault()
    request.mutate({ name, ...requestDetails(fields) }, { onSuccess: onClose })
  }

  return (
    <form onSubmit={submit} className="stack panel">
      <h2>{t('Request an organisation')}</h2>
      <Field label={t('Name')}>
        <input value={name} onChange={(e) => setName(e.target.value)} required minLength={2} maxLength={80} />
      </Field>
      <OrganisationRequestFields values={fields} onChange={setFields} />
      <ErrorNote error={request.error} />
      <div className="row">
        <button className="btn primary" disabled={request.isPending}>
          {t('Send request')}
        </button>
        <button type="button" className="btn" onClick={onClose}>
          {t('Cancel')}
        </button>
      </div>
    </form>
  )
}
