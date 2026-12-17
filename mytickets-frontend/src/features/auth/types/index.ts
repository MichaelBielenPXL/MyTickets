import type { Role } from '@/types'

/**
 * The person's record at one organisation they joined (or run): their details, membership, tokens and cards there.
 * They sign in with their one MyTickets account; each organisation keeps its own record of them.
 */
export interface Membership {
  slug: string
  name: string
  logoUrl: string | null
  /** Null while the person has started joining but has not picked a membership yet. */
  role: Role | null
  tier: string | null
  expiresAt: string | null
  /** Suspended by MyTickets: still listed, but nothing there can be used until it is lifted. */
  suspended: boolean
  userId: string
  email: string
  displayName: string
}

/** What MyTickets staff can do on top of using the site. */
export type PlatformRole = 'None' | 'Staff' | 'Administrator'

/** A request to start an organisation, waiting for MyTickets staff to decide on it. */
export type OrganisationRequest = {
  id: string
  organisationName: string
  status: 'Pending' | 'Approved' | 'Denied'
  /** Why it was denied. */
  decisionReason: string | null
  createdAt: string
  /** The page of the organisation, once approved. */
  organisationSlug: string | null
}

/** The MyTickets account this browser is signed in with. */
export interface Me {
  id: string
  email: string
  displayName: string
  /** Runs at least one organisation. */
  isOwner: boolean
  /** Signed in and not already waiting on a request. */
  canCreateOrganisations: boolean
  platformRole: PlatformRole
  /** Their latest request to start an organisation. */
  organisationRequest: OrganisationRequest | null
  /** Their record at each organisation they joined or run. */
  memberships: Membership[]
}

export interface Credentials {
  email: string
  password: string
  /** Only used when creating an account. */
  displayName?: string
  /** Required for a new platform-level organiser account. */
  organisationName?: string
  /** Set when registering as a member from an existing organisation page. */
  joinOrganisationSlug?: string
  /** Set when signing in on an organisation's page: the account at that organisation. */
  organisationSlug?: string
  /** Creating an account: agreed to the terms of service and privacy policy. Required by the server. */
  acceptTerms?: boolean
  /** Organiser sign-up: what kind of organisation, how many events a year, and anything else to tell us. */
  kind?: string
  expectedEventsPerYear?: number
  message?: string
  /** The language of the emails about the request. */
  language?: string
}

export interface AuthResult {
  id: string
  email?: string
  displayName?: string
  organisationSlug?: string | null
  /** Organiser sign-up: the request filed for their organisation. */
  request?: Pick<OrganisationRequest, 'id' | 'organisationName' | 'status'>
}
