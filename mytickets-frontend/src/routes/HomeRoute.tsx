import { Loading } from '@/components'
import { useMe } from '@/features/auth'
import { LandingPage } from '@/features/landing'
import { StartPage } from '@/features/organisations'

import { AppHeader } from './AppHeader'

/**
 * The address "/": visitors get the page about MyTickets, someone signed in goes on as before (their last organisation,
 * else the list). Nothing shows until it is known which of the two, so a signed-in person never sees the sales page.
 */
export function HomeRoute() {
  const me = useMe()

  // Only the first answer is waited for. When the server could not say (an error, not "nobody"), the header asks
  // again as it appears; waiting for that would take the header away and bring it back, asking again, forever.
  if (me.isPending && me.errorUpdateCount === 0) {
    return (
      <main>
        <Loading />
      </main>
    )
  }

  return (
    <>
      <AppHeader />
      {me.data ? <StartPage /> : <LandingPage />}
    </>
  )
}
