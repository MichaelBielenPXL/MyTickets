import { t } from '@/lib/i18n'

import { ContactForm } from './ContactForm'

/** Questions that the page does not answer go straight to the MyTickets team. */
export function ContactSection() {
  return (
    <section id="contact" className="landing-section landing-contact" aria-labelledby="contact-title">
      <div>
        <h2 id="contact-title" className="landing-heading">
          {t('Contact us')}
        </h2>
        <p className="landing-intro">
          {t(
            'Questions before you start, or about your organisation? Send us a message and we’ll reply by email.',
          )}
        </p>
      </div>
      <div className="landing-contact-panel">
        <ContactForm />
      </div>
    </section>
  )
}
