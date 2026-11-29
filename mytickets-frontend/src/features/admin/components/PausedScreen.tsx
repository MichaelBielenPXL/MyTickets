import { ErrorNote, OrganisationUnavailable } from '@/components'
import { t } from '@/lib/i18n'

import { useResumeOrganisation } from '../api/admin'

/** Manage while the organisation is paused: the same as everyone else sees, plus the way to resume it. */
export function PausedScreen({ slug }: { slug: string }) {
  const resume = useResumeOrganisation(slug)
  return (
    <main className="stack">
      <OrganisationUnavailable />
      <ErrorNote error={resume.error} />
      <div className="row">
        <button
          type="button"
          className="btn primary"
          onClick={() => resume.mutate()}
          disabled={resume.isPending}
        >
          {t('Resume organisation')}
        </button>
      </div>
    </main>
  )
}
