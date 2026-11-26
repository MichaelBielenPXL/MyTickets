import { screen, waitFor, within } from '@testing-library/react'

import { HttpResponse, aMe, apiUrl, http } from '@/test/data'
import { renderApp } from '@/test/render'
import { server } from '@/test/server'

import { PlatformPage } from './PlatformPage'

const page = { at: '/platform', path: '/platform' }

function aRequest(overrides: object = {}) {
  return {
    id: 'r1',
    organisationName: 'Night Owls',
    kind: 'Student club',
    expectedEventsPerYear: 6,
    message: 'We throw parties',
    status: 'Pending',
    createdAt: '2026-11-20T12:00:00Z',
    decidedAt: null,
    decisionReason: null,
    requester: { name: 'Olga', email: 'olga@example.com' },
    organisationSlug: null,
    ...overrides,
  }
}

function signedInAs(platformRole: string, email = 'staff@example.com') {
  server.use(http.get(apiUrl('/auth/me'), () => HttpResponse.json(aMe({ platformRole, email }))))
}

describe('PlatformPage', () => {
  it('shows a waiting request and removes it once approved', async () => {
    signedInAs('Staff')
    let pending = [aRequest()]
    const approved: string[] = []
    let meLoads = 0
    server.use(
      // Approving your own request makes you an organisation's owner: your own organisations reload.
      http.get(apiUrl('/auth/me'), () => {
        meLoads++
        return HttpResponse.json(aMe({ platformRole: 'Staff' }))
      }),
      http.get(apiUrl('/platform/requests'), ({ request }) =>
        HttpResponse.json(new URL(request.url).searchParams.get('status') === 'Pending' ? pending : []),
      ),
      http.post(apiUrl('/platform/requests/r1/approve'), () => {
        approved.push('r1')
        pending = []
        return HttpResponse.json({ slug: 'night-owls' })
      }),
    )
    const { user } = renderApp(<PlatformPage />, page)

    expect(await screen.findByText('Night Owls')).toBeInTheDocument()
    expect(screen.getByText('Requested on 20/11/2026')).toBeInTheDocument()
    const loadsBefore = meLoads
    await user.click(screen.getByRole('button', { name: 'Approve' }))

    await waitFor(() => expect(screen.queryByText('Night Owls')).not.toBeInTheDocument())
    expect(approved).toEqual(['r1'])
    await waitFor(() => expect(meLoads).toBeGreaterThan(loadsBefore))
  })

  it('needs a reason before denying', async () => {
    signedInAs('Staff')
    let body: unknown
    server.use(
      http.get(apiUrl('/platform/requests'), ({ request }) =>
        HttpResponse.json(new URL(request.url).searchParams.get('status') === 'Pending' ? [aRequest()] : []),
      ),
      http.post(apiUrl('/platform/requests/r1/deny'), async ({ request }) => {
        body = await request.json()
        return HttpResponse.json({})
      }),
    )
    const { user } = renderApp(<PlatformPage />, page)

    await user.click(await screen.findByRole('button', { name: 'Deny' }))
    const dialog = within(screen.getByRole('alertdialog'))
    expect(dialog.getByRole('button', { name: 'Deny' })).toBeDisabled()

    await user.type(dialog.getByLabelText(/Reason/), 'Not a real club')
    await user.click(dialog.getByRole('button', { name: 'Deny' }))

    await waitFor(() => expect(body).toEqual({ reason: 'Not a real club' }))
  })

  it('closes the reason dialog once the denial went through, and ignores Escape while it is busy', async () => {
    signedInAs('Staff')
    let release: () => void = () => {}
    const gate = new Promise<void>((resolve) => (release = resolve))
    server.use(
      http.get(apiUrl('/platform/requests'), ({ request }) =>
        HttpResponse.json(new URL(request.url).searchParams.get('status') === 'Pending' ? [aRequest()] : []),
      ),
      http.post(apiUrl('/platform/requests/r1/deny'), async () => {
        await gate
        return HttpResponse.json({})
      }),
    )
    const { user } = renderApp(<PlatformPage />, page)

    await user.click(await screen.findByRole('button', { name: 'Deny' }))
    await user.type(screen.getByLabelText(/Reason/), 'Not a real club')
    await user.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Deny' }))

    await user.keyboard('{Escape}')
    expect(screen.getByRole('alertdialog')).toBeInTheDocument()

    release()
    await waitFor(() => expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument())
  })

  it('suspends an organisation with a reason', async () => {
    signedInAs('Staff')
    let body: unknown
    server.use(
      http.get(apiUrl('/platform/requests'), () => HttpResponse.json([])),
      http.get(apiUrl('/platform/organisations'), () =>
        HttpResponse.json([
          {
            id: 'o1',
            slug: 'night-owls',
            name: 'Night Owls',
            createdAt: '2026-11-01T00:00:00Z',
            owners: ['olga@example.com'],
            suspendedAt: null,
            suspendedReason: null,
          },
        ]),
      ),
      http.post(apiUrl('/platform/organisations/o1/suspend'), async ({ request }) => {
        body = await request.json()
        return HttpResponse.json({})
      }),
    )
    const { user } = renderApp(<PlatformPage />, page)

    await user.click(await screen.findByRole('button', { name: 'Organisations' }))
    expect(await screen.findByText(/Created on 01\/11\/2026/)).toBeInTheDocument()
    await user.click(await screen.findByRole('button', { name: 'Suspend' }))
    const dialog = within(screen.getByRole('alertdialog'))
    await user.type(dialog.getByLabelText('Reason'), 'Fraud')
    await user.click(dialog.getByRole('button', { name: 'Suspend' }))

    await waitFor(() => expect(body).toEqual({ reason: 'Fraud' }))
  })

  it('shows no Staff tab to staff', async () => {
    signedInAs('Staff')
    server.use(http.get(apiUrl('/platform/requests'), () => HttpResponse.json([])))
    renderApp(<PlatformPage />, page)

    expect(await screen.findByRole('button', { name: 'Requests' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Staff' })).not.toBeInTheDocument()
  })

  describe('the Staff tab', () => {
    const staff = [
      { id: 'a1', name: 'Dana', email: 'dana@example.com', role: 'Administrator', isDefault: true },
      { id: 'a2', name: 'Sam', email: 'sam@example.com', role: 'Staff', isDefault: false },
    ]

    async function openStaffTab(viewerEmail: string) {
      signedInAs('Administrator', viewerEmail)
      server.use(
        http.get(apiUrl('/platform/requests'), () => HttpResponse.json([])),
        http.get(apiUrl('/platform/staff'), () => HttpResponse.json(staff)),
      )
      const view = renderApp(<PlatformPage />, page)
      await view.user.click(await screen.findByRole('button', { name: 'Staff' }))
      await screen.findByText('Sam')
      return view
    }

    it('lets the default administrator grant Administrator, and gives the default row no controls', async () => {
      await openStaffTab('DANA@example.com')

      expect(screen.getByRole('option', { name: 'Administrator' })).toBeEnabled()
      expect(screen.getAllByRole('combobox')).toHaveLength(1)
    })

    it('stops other administrators granting Administrator', async () => {
      await openStaffTab('other-admin@example.com')

      expect(screen.getByRole('option', { name: 'Administrator' })).toBeDisabled()
    })
  })

  it('shows not-found to someone who is not platform staff', async () => {
    signedInAs('None')
    renderApp(<PlatformPage />, page)

    expect(await screen.findByRole('heading', { name: 'Page not found' })).toBeInTheDocument()
  })
})
