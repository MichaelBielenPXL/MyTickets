import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'

import { LanguageProvider } from '@/lib/i18n'
import { anOrganisationRequest } from '@/test/data'

import { OrganisationRequestStatus } from './OrganisationRequestStatus'

function renderStatus(overrides: object, onRequestAgain = vi.fn()) {
  render(
    <MemoryRouter>
      <LanguageProvider>
        <OrganisationRequestStatus
          request={anOrganisationRequest(overrides) as never}
          onRequestAgain={onRequestAgain}
        />
      </LanguageProvider>
    </MemoryRouter>,
  )
  return onRequestAgain
}

describe('OrganisationRequestStatus', () => {
  it('says a pending request is waiting', () => {
    renderStatus({ status: 'Pending' })

    expect(screen.getByRole('status')).toHaveTextContent('Request received')
    expect(screen.getByRole('status')).toHaveTextContent('Moonlight Society')
    expect(screen.queryByRole('button')).not.toBeInTheDocument()
  })

  it('shows why a request was denied and offers a new one', async () => {
    const onRequestAgain = renderStatus({ status: 'Denied', decisionReason: 'Not enough detail.' })

    expect(screen.getByRole('status')).toHaveTextContent('Not enough detail.')
    await userEvent.click(screen.getByRole('button', { name: 'Send a new request' }))
    expect(onRequestAgain).toHaveBeenCalled()
  })

  it('links an approved request to the new organisation', () => {
    renderStatus({ status: 'Approved', organisationSlug: 'moonlight-society' })

    expect(screen.getByRole('link', { name: /Open Moonlight Society/ })).toHaveAttribute(
      'href',
      '/moonlight-society/admin',
    )
  })
})
