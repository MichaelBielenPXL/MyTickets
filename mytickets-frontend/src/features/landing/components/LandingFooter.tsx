import { Link } from 'react-router-dom'

import { t } from '@/lib/i18n'

/** The small print at the bottom: legal pages and the way back in. */
export function LandingFooter() {
  return (
    <footer className="landing-footer">
      <span className="landing-footer-name">{t('MyTickets')}</span>
      <nav aria-label={t('Footer')}>
        <Link to="/terms">{t('Terms of service')}</Link>
        <Link to="/privacy">{t('Privacy policy')}</Link>
        <a href="#contact">{t('Contact')}</a>
        <Link to="/login">{t('Sign in')}</Link>
      </nav>
    </footer>
  )
}
