import { t } from '@/lib/i18n'

/** The questions organisers ask before they start. */
export function Faq() {
  const questions = [
    {
      question: t('Who pays the fee?'),
      answer: t(
        'Your organisation does: the small fee is taken from each ticket sold. You decide whether to include it in your ticket price.',
      ),
    },
    {
      question: t('How do payouts work?'),
      answer: t('Payments run through Stripe, which pays the money out to your organisation’s bank account.'),
    },
    {
      question: t('Do guests need an app?'),
      answer: t('No. MyTickets works in the browser on any phone or computer, for guests and for your team.'),
    },
    {
      question: t('Can I run several organisations?'),
      answer: t(
        'Yes. One MyTickets account can run several organisations, and you switch between them at the top.',
      ),
    },
  ]

  return (
    <section id="faq" className="landing-section" aria-labelledby="faq-title">
      <h2 id="faq-title" className="landing-heading">
        {t('Questions')}
      </h2>
      <div className="landing-faq">
        {questions.map((item) => (
          <details key={item.question}>
            <summary>
              {item.question}
              <svg viewBox="0 0 24 24" aria-hidden="true">
                <path d="M12 5v14M5 12h14" />
              </svg>
            </summary>
            <p>{item.answer}</p>
          </details>
        ))}
      </div>
    </section>
  )
}
