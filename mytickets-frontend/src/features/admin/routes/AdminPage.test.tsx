import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'

import { HttpResponse, apiUrl, http, jsonError } from '@/test/data'
import { renderApp } from '@/test/render'
import { server } from '@/test/server'

import { ADMIN_SECTIONS } from '../sections'
import { AdminPage } from './AdminPage'

const settingsUrl = apiUrl('/orgs/night-owls/admin/organisation')
const unavailable = 'This organisation is currently unavailable'

const openAt = (tab: string) =>
  renderApp(<AdminPage />, { at: `/night-owls/admin?tab=${tab}`, path: '/:slug/admin' })

describe('AdminPage', () => {
  it.each(Object.keys(ADMIN_SECTIONS))(
    'is only the unavailable screen and Resume while paused, also at %s',
    async (tab) => {
      server.use(http.get(settingsUrl, () => HttpResponse.json({ name: 'Night Owls', pausedByOwner: true })))
      openAt(tab)

      // Nothing of Manage shows while it is still finding out either.
      expect(screen.queryByRole('heading', { name: 'Manage' })).not.toBeInTheDocument()
      expect(await screen.findAllByText(unavailable)).toHaveLength(1)
      expect(screen.getAllByRole('button')).toEqual([
        screen.getByRole('button', { name: 'Resume organisation' }),
      ])
      expect(screen.queryByRole('navigation')).not.toBeInTheDocument()
      expect(screen.queryByRole('link')).not.toBeInTheDocument()
    },
  )

  it('resumes in one click', async () => {
    let resumed = 0
    server.use(
      http.get(settingsUrl, () => HttpResponse.json({ name: 'Night Owls', pausedByOwner: true })),
      http.post(`${settingsUrl}/resume`, () => {
        resumed++
        return HttpResponse.json({})
      }),
    )
    openAt('settings')

    await userEvent.click(await screen.findByRole('button', { name: 'Resume organisation' }))
    await vi.waitFor(() => expect(resumed).toBe(1))
  })

  it('offers no way to resume when the platform suspended it', async () => {
    server.use(
      http.get(settingsUrl, () =>
        jsonError(423, 'This organisation is suspended.', { code: 'organisation-suspended' }),
      ),
    )
    openAt('events')

    expect(await screen.findByText(unavailable)).toBeInTheDocument()
    expect(screen.queryByRole('button')).not.toBeInTheDocument()
  })
})
