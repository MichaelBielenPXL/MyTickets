import { type FormEvent, useState } from 'react'

import { ErrorNote, Field } from '@/components'
import { t } from '@/lib/i18n'

import { useSendContactMessage } from '../api/contact'

const empty = { name: '', email: '', organisation: '', message: '', website: '' }

/** A question for the MyTickets team, by email. Once sent, the form makes way for a thank-you. */
export function ContactForm() {
  const [fields, setFields] = useState(empty)
  const send = useSendContactMessage()

  const set = (field: keyof typeof empty) => (value: string) =>
    setFields((current) => ({ ...current, [field]: value }))

  function submit(event: FormEvent) {
    event.preventDefault()
    send.mutate({
      name: fields.name.trim(),
      email: fields.email.trim(),
      organisation: fields.organisation.trim() || undefined,
      message: fields.message.trim(),
      website: fields.website,
    })
  }

  if (send.isSuccess) {
    return (
      <p className="landing-thanks" role="status">
        {t("Thanks — we'll get back to you soon.")}
      </p>
    )
  }

  return (
    <form onSubmit={submit} className="landing-form" aria-label={t('Contact us')}>
      <div className="landing-form-pair">
        <Field label={t('Name')}>
          <input
            name="name"
            value={fields.name}
            onChange={(e) => set('name')(e.target.value)}
            autoComplete="name"
            maxLength={80}
            required
          />
        </Field>
        <Field label={t('Email')}>
          <input
            type="email"
            name="email"
            value={fields.email}
            onChange={(e) => set('email')(e.target.value)}
            autoComplete="email"
            required
          />
        </Field>
      </div>
      <Field label={t('{field} (optional)', { field: t('Organisation') })}>
        <input
          name="organisation"
          value={fields.organisation}
          onChange={(e) => set('organisation')(e.target.value)}
          autoComplete="organization"
          maxLength={120}
        />
      </Field>
      <Field label={t('Message')}>
        <textarea
          name="message"
          value={fields.message}
          onChange={(e) => set('message')(e.target.value)}
          rows={5}
          minLength={10}
          maxLength={2000}
          required
        />
      </Field>
      {/* Bots fill in every field; people never see this one. */}
      <div className="landing-trap" aria-hidden="true">
        <input
          name="website"
          value={fields.website}
          onChange={(e) => set('website')(e.target.value)}
          tabIndex={-1}
          autoComplete="off"
        />
      </div>
      <ErrorNote error={send.error} />
      <button className="btn primary landing-send" disabled={send.isPending}>
        {send.isPending ? t('One moment…') : t('Send message')}
      </button>
    </form>
  )
}
