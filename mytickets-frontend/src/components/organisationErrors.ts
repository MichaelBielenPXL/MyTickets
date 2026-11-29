import { ApiError } from '@/lib/api-client'

/** Suspended by the platform, or paused by its own admins: either way the organisation can't be used now. */
export const isSuspended = (error: unknown) =>
  error instanceof ApiError &&
  (error.body.code === 'organisation-suspended' || error.body.code === 'organisation-paused')

export const isPausedByOwner = (error: unknown) =>
  error instanceof ApiError && error.body.code === 'organisation-paused'
