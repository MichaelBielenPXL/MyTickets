/** What was typed, as text: turned into an organisation request when sending. */
export type RequestFieldValues = { kind: string; expectedEvents: string; message: string }

export const emptyRequestFields: RequestFieldValues = { kind: '', expectedEvents: '', message: '' }

/** The optional answers that help MyTickets decide on a request. */
export function requestDetails({ kind, expectedEvents, message }: RequestFieldValues) {
  return {
    ...(kind.trim() ? { kind: kind.trim() } : {}),
    ...(expectedEvents.trim() ? { expectedEventsPerYear: Number(expectedEvents) } : {}),
    ...(message.trim() ? { message: message.trim() } : {}),
  }
}
