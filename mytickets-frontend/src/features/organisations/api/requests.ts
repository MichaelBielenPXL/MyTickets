import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { type OrganisationRequest, meQueryKey } from '@/features/auth'
import { api } from '@/lib/api-client'
import { getLanguage } from '@/lib/i18n'

import { organisationKeys } from './organisations'

export const organisationRequestKey = ['organisation-request'] as const

/** What an organiser tells MyTickets about the organisation they want to start. */
export type OrganisationRequestDetails = {
  kind?: string
  expectedEventsPerYear?: number
  message?: string
}

/** The signed-in person's latest request to start an organisation, or null if they never made one. */
export function useMyOrganisationRequest() {
  return useQuery({
    queryKey: organisationRequestKey,
    queryFn: () => api.get<OrganisationRequest | null>('/orgs/requests/mine'),
  })
}

/** Asks MyTickets to start an organisation. Staff decide; the answer comes by email and shows on the home page. */
export function useRequestOrganisation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (request: { name: string } & OrganisationRequestDetails) =>
      api.post<{ request: Pick<OrganisationRequest, 'id' | 'organisationName' | 'status'> }>('/orgs', {
        ...request,
        language: getLanguage(),
      }),
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: organisationRequestKey }),
        queryClient.invalidateQueries({ queryKey: organisationKeys.list }),
        // The account carries its request, and whether it may ask again.
        queryClient.invalidateQueries({ queryKey: meQueryKey }),
      ]),
  })
}
