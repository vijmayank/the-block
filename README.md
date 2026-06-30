# The Block — Vehicle Auction Platform

A full-stack buyer-side vehicle auction prototype built for the OPENLANE take-home challenge.

Browse 200 vehicles, inspect condition and specs, place bids, and watch competing AI bots bid against you in real time.

---

## Stack

| Layer | Technology |
|---|---|
| Frontend | React 19 + Vite + TypeScript + Tailwind CSS v4 + shadcn/ui |
| Backend | ASP.NET Core 8 Web API + EF Core 8 + SQLite |
| Real-time | SignalR (WebSockets) |
| AI bidding | Claude Haiku via Anthropic SDK |
| Photos | Unsplash API (optional) |
| Tests | xUnit + Moq (backend) · Vitest + Testing Library (frontend) |

---

## How to Run

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org)

### 1. Start the backend

```bash
cd backend/TheBlock.Api
dotnet run
```

The API starts at **http://localhost:5000**.
Swagger UI is available at **http://localhost:5000/swagger**.

On first run the database is created and seeded automatically from `data/vehicles.json`. This takes a few seconds. If an Unsplash key is configured (see below), real car photos are fetched during seeding — expect about 30 seconds.

### 2. Start the frontend

In a separate terminal:

```bash
cd frontend
npm install
npm run dev
```

The app opens at **http://localhost:5173**.

The frontend proxies `/api` and `/hubs` to the backend, so both must be running.

---

## API Keys (both optional)

The app works fully without either key — vehicles load with placeholder images and bots don't appear.

Create `backend/TheBlock.Api/appsettings.Development.json` (already gitignored):

```json
{
  "UNSPLASH_ACCESS_KEY": "your_unsplash_access_key",
  "ANTHROPIC_API_KEY":   "your_anthropic_api_key"
}
```

If you add keys after the database has already been seeded, delete `backend/TheBlock.Api/auction.db` first so it re-seeds with photos and bot bidding active.

| Key | Where to get it | Effect |
|---|---|---|
| `UNSPLASH_ACCESS_KEY` | [unsplash.com/developers](https://unsplash.com/developers) (free) | Real car photos fetched at seed time per make/model |
| `ANTHROPIC_API_KEY` | [console.anthropic.com](https://console.anthropic.com) | AI bots evaluate and counter-bid on live auctions |

---

## Running Tests

```bash
# Backend — 23 tests
cd backend
dotnet test

# Frontend — 22 tests
cd frontend
npm test
```

---

## What I Built

A complete buyer-side auction experience:

- **Inventory page** — grid/list toggle, full-text search, and a filter sidebar (make, body style, fuel type, province, price range, condition grade, title status) with server-side filtering and pagination
- **Vehicle detail page** — image carousel with keyboard navigation, full specs, condition grade, damage notes, and a live bid feed
- **Bidding** — server-validated (amount must exceed current bid), persisted to SQLite, and broadcast in real time via SignalR to all viewers of that vehicle
- **AI competing bidders** — Claude Haiku bots evaluate vehicle condition, price, and title status to decide whether and how much to bid. They react to human bids within a few seconds and also bid autonomously every 30 seconds
- **Global bot feed** — a toast notification in the corner shows bot bids across all active auctions
- **Responsive** — works on mobile, tablet, and desktop; the filter sidebar becomes a slide-in drawer on mobile

---

## Notable Decisions

### Full-stack over frontend-only

The challenge permits a frontend-only implementation but a backend is the right call for auctions: bids require server-side validation (no underbidding), persistence (bids survive refresh), and cross-client consistency (everyone sees the same current price). ASP.NET Core was the natural choice given the team context.

### SQLite + EF Core, not in-memory or Postgres

SQLite means zero setup for whoever clones the repo — no Docker, no database server, no connection strings. The `.db` file is created on first run. EF Core provides real ORM querying. `Vehicle.CurrentBidAmount` and `Vehicle.BidCount` are denormalized on the Vehicle row (updated on each bid) to keep the inventory list query simple and avoid per-row aggregates.

### SignalR over polling

An auction where you have to refresh to see new bids isn't an auction. SignalR pushes `BidPlaced` events to all clients watching a vehicle. The `useBidHub` hook manages the lifecycle in React. Separate groups (`vehicle-{id}` per detail page, `global-bot-bids` for the toast feed) keep traffic targeted.

### Claude Haiku for competing bidders

Static rule-based bots bid predictably and feel fake. Haiku receives vehicle context (condition grade, title status, damage notes, current price, mileage) and decides whether to bid and at what amount. This makes the auction feel alive — a salvage-title vehicle with hail damage gets different treatment than a clean-title SUV with 20k km. Bots are completely non-critical: if the API key is absent or a call fails, the error is logged at Warning and silently skipped.

### Unsplash photos fetched at seed time

Photos are fetched once during database seeding (not on every page load), stored on the Vehicle row, and served directly. No per-request Unsplash calls, no frontend fallback logic. A three-step query fallback (`{year} {make} {model}` → `{make} {model}` → `{make} car`) handles obscure models. Cache key is `{make}:{model}` so multiple model years share one lookup, keeping total requests within the free tier's 50/hour limit.

### 3-layer backend architecture

`VehiclesController → VehicleService → VehicleRepository` separates HTTP concerns, business logic, and data access. The controller is a thin shell. This makes the service independently testable and keeps query logic out of the controller.

---

## Assumptions and Scope

- Authentication and user accounts are out of scope per the challenge brief
- Auction timers in `vehicles.json` are normalized to run relative to "now" — auctions expire 7 days from the current time on first seed
- Reserve prices are shown to the buyer (visible "reserve not met" indicator) — a real platform might hide this
- The Unsplash free tier is 50 requests/hour; seeding 200 vehicles with ~30 distinct make/model combos fits comfortably within this
- Bot bids are attributed to named personas (`CarHunter_Mike`, `DealerBot_ON`, etc.) but there is no per-bot state or strategy persistence across sessions

---

## What I'd Add With More Time

- **Auction end state** — winner announcement, "auction closed" UI, won't accept new bids
- **Watchlist** — bookmark vehicles and get notified of new bids
- **Live inventory price ticker** — SignalR update on the inventory card when a bot bids on a vehicle you're browsing
- **Bid increment suggestions** — show the buyer a recommended next bid based on current price tier
- **Bot personalities** — give each named bot a persistent budget and risk tolerance so their bidding patterns are consistent across sessions
- **Optimistic UI** — show the user's bid immediately before the server confirms, roll back on error
