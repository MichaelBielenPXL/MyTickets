import { Link } from 'react-router-dom'

import { t } from '@/lib/i18n'

/** The first screen: what MyTickets is, who it is for, and the two ways in. */
export function Hero() {
  return (
    <section className="landing-hero" aria-labelledby="landing-title">
      <div className="landing-hero-text">
        <h1 id="landing-title">{t('Tickets, memberships and NFC credit for your organisation')}</h1>
        <p className="landing-lede">
          {t(
            'For youth movements, student clubs and party organisers. Sell tickets online, run your memberships, and let guests pay at the door and the bar with credit on an NFC card.',
          )}
        </p>
        <div className="landing-actions">
          <Link className="btn primary" to="/register">
            {t('Start your organisation')}
          </Link>
          <Link className="btn ghost" to="/login">
            {t('Sign in')}
          </Link>
        </div>
      </div>
      <TicketAndCard />
    </section>
  )
}

/** A drawn ticket in front of an NFC card: the two things guests carry. Decoration only. */
function TicketAndCard() {
  return (
    <div className="landing-art" aria-hidden="true">
      <div className="landing-card">
        <svg viewBox="0 0 24 24" className="landing-card-waves">
          <path d="M8.5 8.5a5 5 0 0 1 0 7M12 6a8.5 8.5 0 0 1 0 12M15.5 3.5a12 12 0 0 1 0 17" />
        </svg>
        <span className="landing-card-chip" />
        <span className="landing-card-name">{t('MyTickets')}</span>
      </div>
      <div className="landing-ticket">
        <div className="landing-ticket-main">
          <svg viewBox="0 0 24 24" className="landing-ticket-mark">
            <path d="M4 5.5A1.5 1.5 0 0 1 5.5 4h13A1.5 1.5 0 0 1 20 5.5v3.1a3.5 3.5 0 0 0 0 6.8v3.1a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 18.5v-3.1a3.5 3.5 0 0 0 0-6.8z" />
          </svg>
          <span className="landing-ticket-kind">{t('Ticket')}</span>
        </div>
        <div className="landing-ticket-stub">
          <Code />
        </div>
      </div>
    </div>
  )
}

// A fixed pattern that reads as a scannable code at a glance; it encodes nothing.
const CELLS = [
  '1110100111',
  '1010010101',
  '1110101111',
  '0001100000',
  '1011011010',
  '0100110110',
  '0001010001',
  '1110011010',
  '1010110100',
  '1110101011',
]

function Code() {
  return (
    <svg viewBox="0 0 10 10" className="landing-code" shapeRendering="crispEdges">
      {CELLS.flatMap((row, y) =>
        [...row].map((cell, x) =>
          cell === '1' ? <rect key={`${x}-${y}`} x={x} y={y} width="1" height="1" /> : null,
        ),
      )}
    </svg>
  )
}
