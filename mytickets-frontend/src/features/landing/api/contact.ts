import { useMutation } from '@tanstack/react-query'

import { api } from '@/lib/api-client'

/** What a visitor writes to MyTickets. `website` is a trap for bots: people never see it, so it stays empty. */
export type ContactMessage = {
  name: string
  email: string
  organisation?: string
  message: string
  website: string
}

/** Sends a message from the front page to the MyTickets team. */
export function useSendContactMessage() {
  return useMutation({
    mutationFn: (message: ContactMessage) => api.post<void>('/contact', message),
  })
}
