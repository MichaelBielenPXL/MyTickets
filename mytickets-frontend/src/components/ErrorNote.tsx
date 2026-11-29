import type { ReactNode } from 'react'

import { errorText } from '@/utils/format'

import { OrganisationUnavailable } from './OrganisationUnavailable'
import { isSuspended } from './organisationErrors'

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
