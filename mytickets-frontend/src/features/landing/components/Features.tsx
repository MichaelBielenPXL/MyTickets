import type { ReactNode } from 'react'

import { t } from '@/lib/i18n'

/** What an organisation gets: only what MyTickets does today. */
export function Features() {
  const features: { title: string; text: string; icon: ReactNode }[] = [
    {
      title: t('Online ticket sales'),
      text: t('Put an event online with a fixed number of tickets and sell them from your own page.'),
      icon: <path d="M4 7h16v3a2 2 0 0 0 0 4v3H4v-3a2 2 0 0 0 0-4zM14 7v10" />,
    },
    {
      title: t('Memberships'),
      text: t('Offer one or more membership types, open to all or by approval, with member prices.'),
      icon: (
        <path d="M9 11a3 3 0 1 0 0-6 3 3 0 0 0 0 6ZM3.5 19a5.5 5.5 0 0 1 11 0M16 5.5a3 3 0 0 1 0 5.5M17.5 14a5 5 0 0 1 3 5" />
      ),
    },
    {
      title: t('Credit wallet and top-ups'),
      text: t(
        'Guests keep credit with your organisation and top it up online, ready to spend at your events.',
      ),
      icon: (
        <path d="M4 7.5A1.5 1.5 0 0 1 5.5 6h13A1.5 1.5 0 0 1 20 7.5v9a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 16.5zM15 12h2M4 9.5h16" />
      ),
    },
    {
      title: t('NFC cards at the door and bar'),
      text: t("Link a card to a guest's account, then tap it to let them in or to pay for drinks."),
      icon: <path d="M8.5 8.5a5 5 0 0 1 0 7M12 6a8.5 8.5 0 0 1 0 12M15.5 3.5a12 12 0 0 1 0 17" />,
    },
    {
      title: t('Bar till (POS)'),
      text: t('A till on any phone or tablet: tap the drinks, tap the card, and the credit is paid.'),
      icon: <path d="M5 4h14v16H5zM8 8h8M8 12h2M12 12h2M8 16h2M12 16h2M16 12v4" />,
    },
    {
      title: t('Tickets by email'),
      text: t('Guests get their ticket by email as soon as they buy it, and find it in their account too.'),
      icon: <path d="M4 6h16v12H4zM4 7l8 6 8-6" />,
    },
    {
      title: t('Your own branded page'),
      text: t('A page for your organisation on mytickets.be, with your logo and your colour.'),
      icon: <path d="M4 5h16v14H4zM4 9h16M7 7h.01M9.5 7h.01M8 13h5M8 16h8" />,
    },
  ]

  return (
    <section id="features" className="landing-section" aria-labelledby="features-title">
      <h2 id="features-title" className="landing-heading">
        {t('Everything for your events, in one place')}
      </h2>
      <p className="landing-intro">
        {t(
          'From the first ticket to the last drink at the bar, guests use one account with your organisation.',
        )}
      </p>
      <ul className="landing-features">
        {features.map((feature) => (
          <li key={feature.title}>
            <svg viewBox="0 0 24 24" className="landing-icon" aria-hidden="true">
              {feature.icon}
            </svg>
            <h3>{feature.title}</h3>
            <p>{feature.text}</p>
          </li>
        ))}
      </ul>
    </section>
  )
}
