import type { ReactNode } from 'react'

import { ApiError } from '@/lib/api-client'
import { t } from '@/lib/i18n'
import { errorText } from '@/utils/format'

type ErrorNoteProps = {
  /** Text to show, or an error straight from a query or mutation. Renders nothing when empty. */
  children?: ReactNode
  error?: unknown
}

export function ErrorNote({ children, error }: ErrorNoteProps) {
  // Everything of a suspended organisation answers the same; the page then just says it can't be used.
  if (!children && isSuspended(error)) return <OrganisationUnavailable />
  const message = children || (error ? errorText(error) : null)
  if (!message) return null
  return (
    <p className="note error" role="alert">
      {message}
    </p>
  )
}

const isSuspended = (error: unknown) =>
  error instanceof ApiError && error.body.code === 'organisation-suspended'

function OrganisationUnavailable() {
  return (
    <div role="alert">
      <h1>{t('This organisation is currently unavailable')}</h1>
    </div>
  )
}
