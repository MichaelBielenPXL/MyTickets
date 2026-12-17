import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'

import { HttpResponse, apiUrl, http } from '@/test/data'
import { renderApp } from '@/test/render'
import { server } from '@/test/server'

import { PausePanel } from './PausePanel'

const base = '/orgs/night-owls/admin/organisation'

function serve() {
  const calls = { paused: [] as unknown[] }
  server.use(
    http.post(apiUrl(`${base}/pause`), async ({ request }) => {
      calls.paused.push(await request.json())
      return HttpResponse.json({})
    }),
  )
  return calls
}

describe('PausePanel', () => {
  it('only pauses once the organisation’s name is typed exactly', async () => {
    const calls = serve()
    const user = userEvent.setup()
    renderApp(<PausePanel slug="night-owls" name="Night Owls" />)

    await user.click(screen.getByRole('button', { name: 'Pause organisation…' }))
    const dialog = await screen.findByRole('alertdialog')
    const confirm = within(dialog).getByRole('button', { name: 'Pause organisation' })
    expect(confirm).toBeDisabled()

    const field = within(dialog).getByLabelText('Type Night Owls to confirm')
    await user.type(field, 'night owls')
    expect(confirm).toBeDisabled()

    await user.clear(field)
    await user.type(field, 'Night Owls')
    expect(confirm).toBeEnabled()
    await user.click(confirm)

    await vi.waitFor(() => expect(calls.paused).toEqual([{ confirmName: 'Night Owls' }]))
  })
})
