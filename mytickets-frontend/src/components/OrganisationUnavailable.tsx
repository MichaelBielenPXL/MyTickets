import { t } from '@/lib/i18n'

/** All there is to see of an organisation that is suspended, or paused by its own admins. */
export function OrganisationUnavailable() {
  return (
    <div role="alert">
      <h1>{t('This organisation is currently unavailable')}</h1>
    </div>
  )
}
