import { screen, within } from '@testing-library/react'

import { AppRoutes } from '@/routes/AppRoutes'
import { HttpResponse, aMe, anOrganisation, apiUrl, http, jsonError } from '@/test/data'
import { renderApp } from '@/test/render'
import { server } from '@/test/server'

function signedOut() {
  server.use(http.get(apiUrl('/auth/me'), () => HttpResponse.json({}, { status: 401 })))
}

describe('LandingPage', () => {
  beforeEach(() => localStorage.clear())

  it('sells MyTickets to a visitor and leads them to start an organisation or sign in', async () => {
    signedOut()
    renderApp(<AppRoutes />, { at: '/', path: '*' })

    const hero = await screen.findByRole('heading', { level: 1 })
    expect(hero).toHaveTextContent(/tickets/i)
    const heroSection = hero.closest('section')!
    expect(within(heroSection).getByRole('link', { name: 'Start your organisation' })).toHaveAttribute(
      'href',
      '/register',
    )
    expect(within(heroSection).getByRole('link', { name: 'Sign in' })).toHaveAttribute('href', '/login')
  })

  it('has its sections in order after the hero', async () => {
    signedOut()
    const { container } = renderApp(<AppRoutes />, { at: '/', path: '*' })
    await screen.findByRole('heading', { level: 1 })

    const ids = [...container.querySelectorAll('section[id]')].map((section) => section.id)
    expect(ids).toEqual(['features', 'how-it-works', 'pricing', 'faq', 'contact'])
  })

  it('names the price model without amounts', async () => {
    signedOut()
    const { container } = renderApp(<AppRoutes />, { at: '/', path: '*' })
    await screen.findByRole('heading', { level: 1 })

    const pricing = container.querySelector<HTMLElement>('#pricing')!
    expect(within(pricing).getByRole('heading', { name: 'Simple pricing' })).toBeInTheDocument()
    expect(pricing).toHaveTextContent('No subscription. You pay a small fee per ticket sold.')
    expect(pricing.textContent).not.toMatch(/[€%]|\d/)
  })

  it('sends the contact form and thanks the visitor', async () => {
    signedOut()
    let sent: unknown
    server.use(
      http.post(apiUrl('/contact'), async ({ request }) => {
        sent = await request.json()
        return new HttpResponse(null, { status: 204 })
      }),
    )
    const { user } = renderApp(<AppRoutes />, { at: '/', path: '*' })

    const form = within(await screen.findByRole('form', { name: 'Contact us' }))
    await user.type(form.getByLabelText('Name'), 'Gijs')
    await user.type(form.getByLabelText('Email'), 'gijs@example.com')
    await user.type(form.getByLabelText(/Organisation/), 'Chiro Hasselt')
    await user.type(form.getByLabelText('Message'), 'We would like to sell tickets for our party.')
    await user.click(form.getByRole('button', { name: 'Send message' }))

    expect(await screen.findByText("Thanks — we'll get back to you soon.")).toBeInTheDocument()
    expect(sent).toEqual({
      name: 'Gijs',
      email: 'gijs@example.com',
      organisation: 'Chiro Hasselt',
      message: 'We would like to sell tickets for our party.',
      website: '',
    })
  })

  it("shows the server's reason when the message is refused", async () => {
    signedOut()
    server.use(
      http.post(apiUrl('/contact'), () => jsonError(400, 'Write a message of at least 10 characters.')),
    )
    const { user } = renderApp(<AppRoutes />, { at: '/', path: '*' })

    const form = within(await screen.findByRole('form', { name: 'Contact us' }))
    await user.type(form.getByLabelText('Name'), 'Gijs')
    await user.type(form.getByLabelText('Email'), 'gijs@example.com')
    await user.type(form.getByLabelText('Message'), 'Hi there!!')
    await user.click(form.getByRole('button', { name: 'Send message' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Write a message of at least 10 characters.')
    expect(screen.queryByText("Thanks — we'll get back to you soon.")).not.toBeInTheDocument()
  })

  it('keeps the spam trap out of reach of people and screen readers', async () => {
    signedOut()
    const { container } = renderApp(<AppRoutes />, { at: '/', path: '*' })
    await screen.findByRole('form', { name: 'Contact us' })

    const trap = container.querySelector<HTMLInputElement>('input[name="website"]')!
    expect(trap.closest('[aria-hidden="true"]')).not.toBeNull()
    expect(trap).toHaveAttribute('tabindex', '-1')
    expect(trap).toHaveAttribute('autocomplete', 'off')
    expect(screen.queryByLabelText(/website/i)).not.toBeInTheDocument()
  })

  it('shows the page, without asking again and again, when the server cannot say who is signed in', async () => {
    let asked = 0
    server.use(
      http.get(apiUrl('/auth/me'), () => {
        asked++
        return jsonError(502, 'Bad gateway')
      }),
    )
    renderApp(<AppRoutes />, { at: '/', path: '*' })

    expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent(/tickets/i)
    await new Promise((resolve) => setTimeout(resolve, 300))
    expect(asked).toBeLessThanOrEqual(3)
    expect(screen.getByRole('heading', { level: 1 })).toBeInTheDocument()
  })

  it('still sends someone signed in straight to their last organisation', async () => {
    localStorage.setItem('mytickets:last-organisation', 'night-owls')
    server.use(
      http.get(apiUrl('/auth/me'), () => HttpResponse.json(aMe())),
      http.get(apiUrl('/orgs/:slug'), () => HttpResponse.json(anOrganisation())),
    )
    renderApp(<AppRoutes />, { at: '/', path: '*' })

    expect(await screen.findByRole('heading', { name: 'Night Owls', level: 1 })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Start your organisation' })).not.toBeInTheDocument()
  })
})
