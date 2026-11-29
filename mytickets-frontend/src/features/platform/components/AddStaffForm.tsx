import { useState } from 'react'

import { ErrorNote, Field } from '@/components'
import { t } from '@/lib/i18n'

import { useAddStaff } from '../api/platform'

/** Invites someone to the platform staff: they get an email to set a password. */
export function AddStaffForm() {
  const add = useAddStaff()
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')

  return (
    <form
      className="stack"
      onSubmit={(event) => {
        event.preventDefault()
        add.mutate(
          { name: name.trim(), email: email.trim() },
          {
            onSuccess: () => {
              setName('')
              setEmail('')
            },
          },
        )
      }}
    >
      <Field label={t('Name')}>
        <input value={name} onChange={(event) => setName(event.target.value)} required />
      </Field>
      <Field label={t('Email')}>
        <input type="email" value={email} onChange={(event) => setEmail(event.target.value)} required />
      </Field>
      <ErrorNote error={add.error} />
      <button type="submit" className="btn primary" disabled={add.isPending}>
        {t('Add staff member')}
      </button>
    </form>
  )
}
