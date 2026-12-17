import { Navigate, Route, Routes, useParams } from 'react-router-dom'

import { AdminPage, MemberPage, PrintCardsPage } from '@/features/admin'
import { AuthPage, ForgotPasswordPage, ResetPasswordPage } from '@/features/auth'
import { CardLinkPage, CardsPage } from '@/features/cards'
import { EventPage } from '@/features/events'
import { LegalPage } from '@/features/legal'
import {
  HomePage,
  JoinPage,
  OrganisationPage,
  ProfilePage,
  RequestReceivedPage,
} from '@/features/organisations'
import { CheckoutPage } from '@/features/payments'
import { PlatformPage } from '@/features/platform'
import { StaffPage, TillPage } from '@/features/staff'
import { TicketsPage } from '@/features/tickets'
import { WalletPage } from '@/features/wallet'

import { AppShell } from './AppShell'
import { HomeRoute } from './HomeRoute'
import { LegacyOrganisationRedirect } from './LegacyOrganisationRedirect'
import { NotFoundPage } from './NotFoundPage'
import { PublicShell } from './PublicShell'
import { SignedOutOnly } from './SignedOutOnly'

export function AppRoutes() {
  return (
    <Routes>
      <Route element={<SignedOutOnly />}>
        <Route path="/login" element={<AuthPage key="login" mode="login" />} />
        <Route path="/register" element={<AuthPage key="register" mode="register" />} />
        <Route path="/:slug/login" element={<AuthPage key="org-login" mode="login" />} />
        <Route path="/:slug/register" element={<AuthPage key="org-register" mode="register" />} />
        <Route path="/forgot-password" element={<ForgotPasswordPage />} />
        <Route path="/reset-password" element={<ResetPasswordPage />} />
        <Route path="/:slug/forgot-password" element={<ForgotPasswordPage />} />
        <Route path="/:slug/reset-password" element={<ResetPasswordPage />} />
      </Route>
      {/* The till on the whole screen: signed in as everywhere, but without the header and tabs. */}
      <Route element={<AppShell bare />}>
        <Route path="/:slug/staff/till" element={<TillPage />} />
      </Route>
      {/* Visitors get the page about MyTickets here, signed in the start page as before. */}
      <Route path="/" element={<HomeRoute />} />
      <Route element={<AppShell />}>
        <Route path="/discover" element={<HomePage />} />
        <Route path="/request-received" element={<RequestReceivedPage />} />
        <Route path="/platform" element={<PlatformPage />} />
        <Route path="/:slug/join" element={<JoinPage />} />
        <Route path="/:slug/profile" element={<ProfilePage />} />
        <Route path="/:slug/tickets" element={<TicketsPage />} />
        <Route path="/:slug/wallet/cards" element={<CardsPage />} />
        {/* Cards moved under the wallet; old links still arrive there. */}
        <Route path="/:slug/cards" element={<CardsMoved />} />
        <Route path="/:slug/checkout/:paymentId" element={<CheckoutPage />} />
        <Route path="/:slug/wallet" element={<WalletPage />} />
        <Route path="/:slug/staff" element={<StaffPage />} />
        <Route path="/:slug/members/:memberId" element={<MemberPage />} />
        <Route path="/:slug/admin" element={<AdminPage />} />
        <Route path="/:slug/admin/cards/print" element={<PrintCardsPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
      <Route element={<PublicShell />}>
        {/* Where a phone lands when a card is held to it: the link written on the chip and printed as its QR. */}
        <Route path="/c/:code" element={<CardLinkPage />} />
        <Route path="/terms" element={<LegalPage key="terms" document="terms" />} />
        <Route path="/privacy" element={<LegalPage key="privacy" document="privacy" />} />
        <Route path="/:slug" element={<OrganisationPage />} />
        <Route path="/:slug/events/:eventId" element={<EventPage />} />
      </Route>
      <Route path="/o/:slug/*" element={<LegacyOrganisationRedirect />} />
    </Routes>
  )
}

function CardsMoved() {
  const { slug = '' } = useParams()
  return <Navigate to={`/${slug}/wallet/cards`} replace />
}
