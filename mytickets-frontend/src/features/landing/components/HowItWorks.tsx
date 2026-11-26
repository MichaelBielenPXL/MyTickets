import { t } from '@/lib/i18n'

/** From request to first sale, in the order it happens. */
export function HowItWorks() {
  const steps = [
    { title: t('Send a request'), text: t('Create your account and tell us about your organisation.') },
    {
      title: t('We review it'),
      text: t('We look at every new organisation and email you once it is approved.'),
    },
    { title: t('Set up your page'), text: t('Add your logo, colour, memberships and your first event.') },
    { title: t('Start selling'), text: t('Share your page. Guests sign up, buy tickets and top up credit.') },
  ]

  return (
    <section id="how-it-works" className="landing-section" aria-labelledby="how-title">
      <h2 id="how-title" className="landing-heading">
        {t('How it works')}
      </h2>
      <ol className="landing-steps">
        {steps.map((step, index) => (
          <li key={step.title}>
            <span className="landing-step-number" aria-hidden="true">
              {index + 1}
            </span>
            <h3>{step.title}</h3>
            <p>{step.text}</p>
          </li>
        ))}
      </ol>
    </section>
  )
}
