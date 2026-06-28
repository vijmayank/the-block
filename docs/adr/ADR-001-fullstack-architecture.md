# ADR-001: Fullstack Architecture for The Block Vehicle Auction Prototype

**Date:** 2026-06-28
**Status:** Accepted
**Deciders:** Project author

---

## Context

The Block is a take-home challenge to build the buyer side of a vehicle auction platform. A dataset of 200 pre-generated vehicles is provided (`data/vehicles.json`). The challenge is scoped to a prototype (~3-4 hours) but evaluated on architectural thinking, product sense, and code quality.

Four significant architectural decisions were made upfront that shape the entire implementation:

1. Whether to build a backend API or go frontend-only
2. How to persist and serve data
3. How to deliver real-time bid updates
4. How to create a compelling, differentiated bidding experience

---

## Decision 1: Full-stack (ASP.NET Core + React) vs. Frontend-only

### Options Considered

| Option | Description |
|---|---|
| Frontend-only | Serve `vehicles.json` from within the React app, simulate bids in React state |
| Full-stack | Add an ASP.NET Core Web API backend, serve data via REST, persist bids to a database |

### Decision: Full-stack (ASP.NET Core + React + Vite)

**Rationale:**

A frontend-only implementation technically meets the minimum requirements, but a full-stack approach demonstrates architectural maturity and better reflects real-world systems:

- Bidding requires server-side validation (amount > current bid) and cross-client consistency — not achievable client-only
- A REST API allows separation of concerns: the frontend is a pure consumer, the backend owns business logic
- ASP.NET Core controllers with EF Core show familiarity with enterprise-grade .NET patterns
- Swagger/OpenAPI docs are generated automatically, aiding the evaluator's walkthrough

**Trade-off accepted:** Higher initial setup cost for a prototype. Mitigated by using a lightweight SQLite database (no Docker, no configuration) and traditional ASP.NET Core controllers — familiar, well-structured, and easy to walk through in an interview.

---

## Decision 2: SQLite + EF Core vs. In-memory data

### Options Considered

| Option | Description |
|---|---|
| In-memory | Load `vehicles.json` into a static list at startup, filter in memory |
| SQLite via EF Core | Seed a local SQLite database from `vehicles.json` on first run, query with EF Core |
| PostgreSQL | Full relational database, requires local install or Docker |

### Decision: SQLite via EF Core

**Rationale:**

- **Bids must survive page refresh** to be meaningful in a live auction context — in-memory state is lost on server restart
- SQLite is self-contained: no database server, no Docker, no configuration for the evaluator. The `.db` file lives alongside the application
- EF Core with SQLite gives real ORM querying, migrations, and relational integrity while remaining prototype-appropriate
- PostgreSQL adds operational overhead (install, connection strings, users) that isn't justified for a 3-4 hour challenge

**Denormalization choice:** `Vehicle.CurrentBidAmount` and `Vehicle.BidCount` are stored as denormalized columns on the Vehicle entity, updated on each bid insert. This avoids expensive `MAX()` + `COUNT()` aggregates on every vehicle list request and keeps the inventory query simple.

---

## Decision 3: SignalR (WebSockets) vs. Polling for real-time bid updates

### Options Considered

| Option | Description |
|---|---|
| Client polling | Frontend calls `GET /api/vehicles/{id}/bids` every 15–30 seconds |
| SignalR | WebSocket hub; server pushes `BidPlaced` events to all connected clients |
| Server-Sent Events (SSE) | One-way push from server to clients; lighter than WebSockets |

### Decision: SignalR

**Rationale:**

- Polling delivers stale data and wastes requests — bad UX for an auction where bid timing matters
- SignalR is the standard real-time library in the ASP.NET Core ecosystem. Demonstrating it directly shows platform knowledge
- SSE is unidirectional — clients can't send bid events back through the same channel, making it a partial solution
- SignalR degrades gracefully to long-polling if WebSockets are unavailable

**Implementation:** Clients join a `vehicle-{id}` group when viewing a vehicle detail page. The server broadcasts `BidPlaced` events to the group on each new bid (human or bot). A custom `useBidHub.ts` hook manages the connection lifecycle in React.

---

## Decision 4: Claude Haiku for AI-powered competing bidders

### Options Considered

| Option | Description |
|---|---|
| Static bots | Background service generates random bids at fixed intervals using simple rules |
| LLM-powered bots | Claude Haiku (Anthropic) is called server-side to decide if/how much to bid based on vehicle context |

### Decision: Claude Haiku (Anthropic SDK)

**Rationale:**

This is the most differentiated feature of the submission. Static bots would create unrealistic bidding patterns — always bidding, always the same increment. Using an LLM allows bots to reason about:

- Is this vehicle's current price a good deal given its condition, mileage, and title status?
- What's a realistic bid increment for this price tier?
- Should a bot back off on a salvage-title vehicle with multiple damage notes?

This creates an auction that feels alive and realistic, not scripted. It also gives the candidate a clear technical talking point during the walkthrough interview.

**Two trigger modes chosen:**
1. **Reactive:** When a human places a bid, a bot may counter-bid within 1–3 seconds (Haiku call + delay)
2. **Autonomous:** A background `IHostedService` wakes every 30 seconds and has Haiku evaluate 1–3 random vehicles

**Failure mode:** Haiku is non-critical. If `ANTHROPIC_API_KEY` is absent or any call fails (timeout, rate limit, API error), the failure is logged at Warning level and silently skipped — no bot bid is placed. Core bidding functionality (human bids, persistence, SignalR) works without it. The README documents this clearly so evaluators know the key is optional.

**Prompt design:** Haiku receives vehicle specs, current auction state, and a framing that nudges it toward realistic behavior (bid when below ~80% estimated market value, realistic increments). Output is constrained to structured JSON: `{ shouldBid: boolean, amount: number, reasoning: string }`.

---

## Decision 5: Unsplash API for vehicle photos

### Options Considered

| Option | Description |
|---|---|
| Placeholder service | Use generic placeholder image services (no cars) |
| Curated static set | Bundle ~20 CC0 car photos, assign by body style |
| Unsplash API — by make/model/year | Query Unsplash with `"{year} {make} {model}"` per vehicle during seeding |

### Decision: Unsplash API with `{year} {make} {model}` query

**Rationale:**

The challenge emphasizes product thinking and UX quality. Car photos are the primary visual element — a compelling detail page requires real car photography. Generic placeholders undermine the editorial aesthetic.

Unsplash's free tier requires no credit card, provides high-quality photography, and supports programmatic querying. Using `year + make + model` as the query produces more specific results than body style alone.

**Seeding strategy:** Photos are fetched during `SeedData.cs` initialization and stored on the Vehicle record in SQLite. This means:
- No Unsplash API calls during normal frontend usage (no latency, no rate limits)
- Photos are consistent across sessions
- The frontend only needs the stored `imageUrl` string

**Fallback chain (applied at seed time):**
1. `UNSPLASH_ACCESS_KEY` present → query `"{year} {make} {model}"` → use first result
2. Empty results → retry with `"{make} {model}"` → use first result
3. Unsplash key absent, call fails, or still no results → use `images[0]` from the vehicle's entry in `vehicles.json` (pre-existing `placehold.co` URLs)

`ImageUrl` is always non-null after seeding. No frontend fallback logic required. The Unsplash key is fully optional — the app renders usably without it.

**API key:** `UNSPLASH_ACCESS_KEY` environment variable (optional). Not committed to source control.

---

## Consequences

**Positive:**
- The prototype demonstrates genuine full-stack thinking, not just a UI over a JSON file
- Real-time bidding via SignalR creates a live auction experience
- Claude Haiku bots make the auction feel competitive and realistic — a clear differentiator
- SQLite means zero setup for the evaluator beyond `dotnet run` and `npm run dev`
- Unsplash photos elevate the visual quality significantly for an editorial/minimal design

**Negative / Trade-offs:**
- Two API keys required (Anthropic + Unsplash) — documented clearly in setup instructions
- Unsplash seeding adds latency to first startup (200 vehicles × Unsplash calls, batched)
- SignalR adds ~200KB to the frontend bundle via `@microsoft/signalr`
- Claude Haiku adds per-bid cost (fractions of a cent) — negligible for a prototype
