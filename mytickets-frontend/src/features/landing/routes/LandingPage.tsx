import { ContactSection } from '../components/ContactSection'
import { Faq } from '../components/Faq'
import { Features } from '../components/Features'
import { Hero } from '../components/Hero'
import { HowItWorks } from '../components/HowItWorks'
import { LandingFooter } from '../components/LandingFooter'
import { Pricing } from '../components/Pricing'

/** The front page for visitors who are not signed in: what MyTickets does for an organisation, and how to start. */
export function LandingPage() {
  return (
    <>
      <main className="landing">
        <Hero />
        <Features />
        <HowItWorks />
        <Pricing />
        <Faq />
        <ContactSection />
      </main>
      <LandingFooter />
    </>
  )
}
