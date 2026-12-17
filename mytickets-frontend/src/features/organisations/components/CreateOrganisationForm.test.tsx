import { screen } from '@testing-library/react'

import { HttpResponse, apiUrl, http } from '@/test/data'
import { renderApp } from '@/test/render'
import { server } from '@/test/server'

import { CreateOrganisationForm } from './CreateOrganisationForm'

describe('CreateOrganisationForm', () => {
  it('asks for an organisation with the details and the language of the emails, then closes', async () => {
    let sent: unknown
    server.use(
      http.post(apiUrl('/orgs'), async ({ request }) => {
        sent = await request.json()
        return HttpResponse.json({ request: { id: 'r1', organisationName: 'Moonlight', status: 'Pending' } })
      }),
    )
    const onClose = vi.fn()
    const { user } = renderApp(<CreateOrganisationForm onClose={onClose} />)

    await user.type(screen.getByLabelText('Name'), 'Moonlight')
    await user.type(screen.getByLabelText(/Events per year/), '4')
    await user.click(screen.getByRole('button', { name: 'Send request' }))

    await vi.waitFor(() => expect(onClose).toHaveBeenCalled())
    expect(sent).toEqual({ name: 'Moonlight', expectedEventsPerYear: 4, language: 'en' })
  })

  it('shows the server answer when a request is already waiting', async () => {
    server.use(
      http.post(apiUrl('/orgs'), () =>
        HttpResponse.json(
          { error: 'You already have a request waiting.', code: 'request-pending' },
          { status: 409 },
        ),
      ),
    )
    const { user } = renderApp(<CreateOrganisationForm onClose={vi.fn()} />)

    await user.type(screen.getByLabelText('Name'), 'Moonlight')
    await user.click(screen.getByRole('button', { name: 'Send request' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('You already have a request waiting.')
  })
})
