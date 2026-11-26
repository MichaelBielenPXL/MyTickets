# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

- Party and event organisers create organisations, publish events, set ticket capacity and membership access, and manage guests at the door.
- Guests join an organisation to buy tickets and use its organisation-specific credit wallet. They can link an NFC card to their account for entry and bar payments.

## Product Purpose

MyTickets is a ticketing platform for parties and events. It gives organisers tools to run events and gives guests an account for tickets, organisation memberships, and credit.

## Positioning

The owner is building MyTickets as an alternative to a ticketing service whose price they do not want to pay. Its confirmed product mechanism is organisation-scoped membership and credit, with an NFC card linked to a guest account.

## Operating Context

- Each organisation has a public page at `mytickets.be/{slug}` for guests to register or log in.
- Guests may belong to multiple organisations; credit belongs to a specific organisation.
- Organisers can manage multiple organisations after their first platform registration.
- A guest can link an NFC card to their account; the card can be scanned at the door and used for bar payments.

## Capabilities and Constraints

- Organisers create events with a fixed ticket inventory and can choose membership access types.
- Organisers request an organisation from the public homepage at `/`, which sells MyTickets to organisers. Platform staff approve or reject each request in the platform area at `/platform`, and can suspend an organisation. The organisation's display name is required in the request; its description/image can be added later.
- Pricing is per ticket, with no subscription. No amounts are published yet.
- Everyone has one MyTickets account (email and password) for every organisation they join or run. Signing up from an organisation page creates that account; the organisation's own record of the person (details, membership, tokens, tickets) is made when they join, and does not automatically join a paid tier.
- Main-page event discovery across all organisations is undecided and not part of the current page request; guests are expected to follow an organisation page link.
- Only an approved request creates an organisation; staff hold platform roles (Administrator is granted only by the default administrator account) and are invited by email.

## Brand Commitments

- The product name is MyTickets.
- Entrytickets' get-started and organisation pages, and Vercel's public marketing pages, are references for inspiration. MyTickets should keep its own identity and product language.

## Evidence on Hand

- A working React/TypeScript/Vite frontend and .NET API exist in this repository.
- Product flows for registration, organisations, events, tickets, credit wallets, and NFC cards are represented in the current codebase and integration tests.
- No customer logos, testimonials, adoption numbers, event photography, or performance claims were provided.

## Product Principles

- Keep guest experiences tied to the organisation they intend to join.
- Make organisation-specific balances and membership terms clear.
- Keep organiser and guest journeys understandable from the public organisation page.
- Do not invent customer proof, scale claims, or pricing promises.
