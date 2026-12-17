import { Link } from 'react-router-dom'

import { t } from '@/lib/i18n'

/** The price model in one sentence. No amounts until the owner has settled them. */
export function Pricing() {
  return (
    <section id="pricing" className="landing-section" aria-labelledby="pricing-title">
      <div className="landing-pricing">
        <h2 id="pricing-title" className="landing-heading">
          {t('Simple pricing')}
        </h2>
        <p className="landing-pricing-text">{t('No subscription. You pay a small fee per ticket sold.')}</p>
        <Link className="btn landing-pricing-action" to="/register">
          {t('Start your organisation')}
        </Link>
      </div>
    </section>
  )
}
