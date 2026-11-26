import { Field } from '@/components'
import { t } from '@/lib/i18n'

import type { RequestFieldValues } from '../utils/request-fields'

type OrganisationRequestFieldsProps = {
  values: RequestFieldValues
  onChange: (values: RequestFieldValues) => void
}

/** The questions about an organisation that people answer when asking to start one. */
export function OrganisationRequestFields({ values, onChange }: OrganisationRequestFieldsProps) {
  return (
    <>
      <Field label={t('What kind of organisation is it?')} hint={t('A student club, a venue, a festival…')}>
        <input
          value={values.kind}
          onChange={(e) => onChange({ ...values, kind: e.target.value })}
          maxLength={80}
        />
      </Field>
      <Field label={t('Events per year')} hint={t('Roughly how many events you expect.')}>
        <input
          type="number"
          inputMode="numeric"
          min={0}
          max={100000}
          value={values.expectedEvents}
          onChange={(e) => onChange({ ...values, expectedEvents: e.target.value })}
        />
      </Field>
      <Field label={t('Anything else we should know?')}>
        <textarea
          value={values.message}
          onChange={(e) => onChange({ ...values, message: e.target.value })}
          rows={3}
          maxLength={2000}
        />
      </Field>
    </>
  )
}
