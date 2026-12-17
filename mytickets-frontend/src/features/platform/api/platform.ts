import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { type PlatformRole, meQueryKey } from '@/features/auth'
import { api } from '@/lib/api-client'
import { getLanguage } from '@/lib/i18n'

export type PlatformRequest = {
  id: string
  organisationName: string
  kind: string | null
  expectedEventsPerYear: number | null
  message: string | null
  status: 'Pending' | 'Approved' | 'Denied'
  createdAt: string
  decidedAt: string | null
  decisionReason: string | null
  requester: { name: string; email: string }
  organisationSlug: string | null
}

export type PlatformOrganisation = {
  id: string
  slug: string
  name: string
  createdAt: string
  owners: string[]
  suspendedAt: string | null
  suspendedReason: string | null
  /** Paused by its own admins rather than suspended by the platform. */
  pausedByOwner: boolean
}

export type StaffMember = {
  id: string
  name: string
  email: string
  role: PlatformRole
  isDefault: boolean
}

export const platformKeys = {
  requests: (status: 'Pending' | 'Decided') => ['platform', 'requests', status] as const,
  allRequests: ['platform', 'requests'] as const,
  organisations: ['platform', 'organisations'] as const,
  staff: ['platform', 'staff'] as const,
}

export function usePlatformRequests(status: 'Pending' | 'Decided') {
  return useQuery({
    queryKey: platformKeys.requests(status),
    queryFn: () => api.get<PlatformRequest[]>(`/platform/requests?status=${status}`),
  })
}

export function usePlatformOrganisations() {
  return useQuery({
    queryKey: platformKeys.organisations,
    queryFn: () => api.get<PlatformOrganisation[]>('/platform/organisations'),
  })
}

export function useStaffMembers() {
  return useQuery({
    queryKey: platformKeys.staff,
    queryFn: () => api.get<StaffMember[]>('/platform/staff'),
  })
}

/** Runs a change, then reloads whatever lists it affects. */
function usePlatformMutation<V>(keys: readonly (readonly string[])[], run: (values: V) => Promise<unknown>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: run,
    onSuccess: () => Promise.all(keys.map((queryKey) => queryClient.invalidateQueries({ queryKey }))),
  })
}

export function useApproveRequest() {
  // Approving creates an organisation, so that list changes too, and so do the approver's own organisations when
  // they approved their own request.
  return usePlatformMutation(
    [platformKeys.allRequests, platformKeys.organisations, meQueryKey],
    (id: string) => api.post<{ slug: string }>(`/platform/requests/${id}/approve`),
  )
}

export function useDenyRequest() {
  return usePlatformMutation([platformKeys.allRequests], (v: { id: string; reason: string }) =>
    api.post(`/platform/requests/${v.id}/deny`, { reason: v.reason }),
  )
}

export function useSuspendOrganisation() {
  return usePlatformMutation([platformKeys.organisations], (v: { id: string; reason: string }) =>
    api.post(`/platform/organisations/${v.id}/suspend`, { reason: v.reason }),
  )
}

export function useUnsuspendOrganisation() {
  return usePlatformMutation([platformKeys.organisations], (id: string) =>
    api.post(`/platform/organisations/${id}/unsuspend`),
  )
}

export function useAddStaff() {
  return usePlatformMutation([platformKeys.staff], (v: { name: string; email: string }) =>
    api.post('/platform/staff', { ...v, language: getLanguage() }),
  )
}

export function useSetStaffRole() {
  return usePlatformMutation([platformKeys.staff], (v: { id: string; role: PlatformRole }) =>
    api.put(`/platform/staff/${v.id}`, { role: v.role }),
  )
}
