# The Block — Vehicle Auction Platform Design Spec

**Date:** 2026-06-28
**Challenge:** OPENLANE take-home — buyer side of a vehicle auction platform
**Stack:** React + Vite + TypeScript (frontend) · ASP.NET Core Web API + SQLite + SignalR (backend)
**AI feature:** Claude Haiku simulates competing bidders in real time

---

## Context

This is a hiring challenge prototype. The goal is to build the buyer side of a vehicle auction platform: browse inventory, inspect vehicle details, and place bids. A dataset of 200 pre-generated vehicles (`data/vehicles.json`) is provided. The prototype must demonstrate product thinking, code quality, and full-stack architecture within a ~3-4 hour timebox.

Key differentiator: Claude Haiku (Anthropic's lightweight LLM) is used server-side to simulate competing bidders, creating a live auction feel with named bots that bid autonomously and in response to human bids.

---

## Project Structure

```
the-block/
├── data/
│   └── vehicles.json                   existing seed data (200 vehicles)
├── frontend/                           React + Vite + TypeScript
│   ├── src/
│   │   ├── components/                 shared UI components
│   │   │   ├── VehicleCard.tsx         inventory grid card
│   │   │   ├── ImageCarousel.tsx       detail page hero images
│   │   │   ├── BidPanel.tsx            sticky bid form + current state
│   │   │   ├── BidFeed.tsx             live scrolling bid history
│   │   │   └── FilterSidebar.tsx       inventory filter controls
│   │   ├── pages/
│   │   │   ├── InventoryPage.tsx       /  — browse + search + filter
│   │   │   └── VehicleDetailPage.tsx   /vehicles/:id — full detail + bidding
│   │   ├── hooks/
│   │   │   └── useBidHub.ts            SignalR connection + event handling
│   │   └── lib/
│   │       └── api.ts                  typed fetch wrappers for all endpoints
│   ├── tailwind.config.ts
│   └── vite.config.ts
├── backend/                            ASP.NET Core Web API
│   ├── Controllers/
│   │   ├── VehiclesController.cs       GET /api/vehicles, GET /api/vehicles/{id}
│   │   └── BidsController.cs           POST /api/vehicles/{id}/bids, GET /api/vehicles/{id}/bids
│   ├── Data/
│   │   ├── AppDbContext.cs             EF Core context
│   │   └── SeedData.cs                 reads vehicles.json, seeds DB + fetches Unsplash URLs
│   ├── Hubs/
│   │   └── BidHub.cs                   SignalR hub, groups by vehicleId
│   ├── Models/
│   │   ├── Vehicle.cs                  EF entity (all fields from JSON + imageUrl)
│   │   └── Bid.cs                      EF entity (id, vehicleId, amount, bidderName, isBot, placedAt)
│   ├── Services/
│   │   ├── BotBiddingService.cs        IHostedService — autonomous + reactive bot bidding
│   │   └── AnthropicService.cs         Claude Haiku client wrapper
│   └── Program.cs                      service registration, CORS, SignalR, Swagger, EF migration
├── docs/
│   ├── adr/
│   │   └── ADR-001-fullstack-architecture.md
│   └── superpowers/specs/
│       └── 2026-06-28-vehicle-auction-design.md   (this file)
└── SUBMISSION.md                        candidate submission notes
```

---

## Data Model

### SQLite via EF Core

**Vehicle** (seeded from `data/vehicles.json` on first run)

| Field | Type | Notes |
|---|---|---|
| Id | string | from JSON |
| Vin | string | |
| LotNumber | string | |
| Year | int | |
| Make | string | |
| Model | string | |
| Trim | string | |
| BodyStyle | string | |
| ExteriorColor | string | |
| InteriorColor | string | |
| Engine | string | |
| Transmission | string | |
| Drivetrain | string | |
| FuelType | string | |
| Odometer | int | km |
| Grade | decimal | 1.0–5.0 |
| ConditionReport | string | |
| DamageNotes | string | JSON array stored as text |
| TitleStatus | string | clean / rebuilt / salvage |
| City | string | |
| Province | string | |
| StartingBid | decimal | |
| ReservePrice | decimal | |
| BuyNowPrice | decimal | nullable |
| AuctionStartTime | datetime | normalized relative to seed time |
| AuctionEndTime | datetime | |
| CurrentBidAmount | decimal | denormalized, updated on each bid |
| BidCount | int | denormalized, updated on each bid |
| SellingDealership | string | |
| PlaceholderImages | string | JSON array from vehicles.json (3–6 placehold.co URLs) |
| ImageUrl | string | Unsplash URL if key available, else PlaceholderImages[0] |

**Bid**

| Field | Type | Notes |
|---|---|---|
| Id | int | PK, auto-increment |
| VehicleId | string | FK → Vehicle.Id |
| Amount | decimal | |
| BidderName | string | human-entered name or bot name |
| IsBot | bool | |
| PlacedAt | datetime | UTC |

---

## API Endpoints

### VehiclesController — `GET /api/vehicles`

Query params: `page` (default 1), `pageSize` (default 20), `search`, `make`, `bodyStyle`, `minPrice`, `maxPrice`, `minGrade`, `titleStatus`, `sort` (enum: `priceAsc`, `priceDesc`, `newestBid`, `gradeDesc`).

Returns paginated list: `{ items: VehicleListDto[], total: int, page: int, pageSize: int }`.

`VehicleListDto`: Id, Year, Make, Model, Trim, BodyStyle, ExteriorColor, Grade, TitleStatus, City, Province, CurrentBidAmount, BidCount, AuctionEndTime, ImageUrl.

### VehiclesController — `GET /api/vehicles/{id}`

Returns `VehicleDetailDto`: all Vehicle fields + last 5 bids as an initial snapshot. The frontend bid feed separately calls `GET /api/vehicles/{id}/bids` for the full 20-bid history.

### BidsController — `POST /api/vehicles/{id}/bids`

Body: `{ amount: number, bidderName: string }`

Validation: amount > currentBid, bidderName non-empty. On success:
1. Inserts Bid record
2. Updates `Vehicle.CurrentBidAmount` and `Vehicle.BidCount`
3. Broadcasts `BidPlaced` event to SignalR group `vehicle-{id}`
4. Triggers reactive Haiku evaluation (async, fire-and-forget with delay)

Returns `201 Created` with the new bid.

### BidsController — `GET /api/vehicles/{id}/bids`

Returns last 20 bids for the vehicle, ordered newest first.

---

## SignalR Hub (`BidHub`)

- Client joins group `vehicle-{vehicleId}` on connecting to detail page
- Client leaves group on disconnect
- Server broadcasts `BidPlaced { vehicleId, bidId, amount, bidderName, isBot, bidCount, placedAt }` to group on any new bid
- Frontend `useBidHub.ts` hook manages connection lifecycle and exposes `latestBid` state

---

## Claude Haiku Integration

### Prompt Template

```
You are a vehicle auction bot deciding whether to bid on this vehicle.

Vehicle: {year} {make} {model} {trim}
Odometer: {odometer}km | Condition Grade: {grade}/5
Condition notes: {conditionReport}
Title status: {titleStatus}
Location: {city}, {province}

Auction state:
- Current bid: ${currentBid}
- Starting bid: ${startingBid}
- Reserve price: ${reservePrice}
- Buy-now price: ${buyNowPrice}
- Number of bids so far: {bidCount}

Should you bid? Consider: is this a good deal given the vehicle's condition and current price?
Bots generally bid when the current price is below 80% of estimated market value.
Increment by a realistic amount ($100–$2000 depending on vehicle price tier).

Respond ONLY with valid JSON:
{ "shouldBid": boolean, "amount": number, "reasoning": string }
If shouldBid is false, amount should be 0.
```

### Bot Name Pool

`["CarHunter_Mike", "DealerBot_ON", "BidMaster99", "QuebecWheels", "TorqueSeeker", "NorthernBuyer", "AutoArena_CA"]`

Each call randomly picks a bot name that hasn't bid most recently on that vehicle.

### Triggers

**Reactive (human bid response):**
- When `POST /api/vehicles/{id}/bids` receives a valid human bid
- `BotBiddingService` is notified with the vehicleId
- After 1–3s random delay, calls Haiku with vehicle context
- If `shouldBid: true`, inserts bot bid and broadcasts via SignalR
- Cap: no bot reacts more than twice per human bid per vehicle

**Autonomous (background timer):**
- `BotBiddingService` (IHostedService) wakes every 30 seconds
- Picks 1–3 random vehicles currently in auction with `BidCount < 10`
- Calls Haiku for each (parallelized)
- Inserts bot bids where `shouldBid: true`

### Error handling and degradation

If `ANTHROPIC_API_KEY` is absent or any Haiku call fails (timeout, rate limit, API error):
- Log the failure at `Warning` level
- Skip silently — no bot bid is placed
- The core auction continues to function: human bids persist, SignalR still broadcasts, bid history is accurate

Bot bidding is an enhancement, not a dependency. The app is fully usable without an Anthropic key.

**README must clearly state:** "Bot bidding requires `ANTHROPIC_API_KEY`. Without it, the auction works normally but no AI competitors will appear."

---

## Frontend Pages

### Inventory Page (`/`)

- **Header:** "The Block" wordmark + simple nav
- **Layout:** Left filter sidebar (240px) + main content area
- **Search:** full-width search bar above grid (searches make, model, year, VIN)
- **Filter sidebar:** Make (multi-select checkboxes), Body Style (chips), Price Range (dual slider), Condition Grade (min slider), Title Status (chips: clean / rebuilt / salvage)
- **Vehicle grid:** 3-col desktop, 2-col tablet, 1-col mobile
- **Card contents:** Unsplash photo (4:3 ratio), year/make/model, current bid in bold, condition grade colored dot, bid count chip, province tag, time remaining badge
- **Sort dropdown:** Price ↑, Price ↓, Most Active, Best Condition
- **Pagination:** standard numbered pagination (20 per page)

### Vehicle Detail Page (`/vehicles/:id`)

**Left column (65%):**
- Hero image (full-width, 16:9)
- Specs grid (2-col): Year, VIN, Odometer, Engine, Transmission, Drivetrain, Fuel, Exterior Color, Interior Color, Body Style, Title Status, Location
- Condition section: Grade indicator bar (1–5), condition report paragraph, damage notes as pill tags
- Dealer section: selling dealership name

**Right column (35%, sticky):**
- Current bid (large, bold)
- Bid count + time remaining
- Bid form: "Your name" input + bid amount input + "Place Bid" button
- Amount auto-fills with `currentBid + 100`
- Error states: amount too low, name required
- Bid history feed: scrolling list of last 20 bids — name, amount, relative time, robot icon for bots
- Toast notification when a new bid arrives via SignalR: "CarHunter_Mike just bid $X"

---

## Image Strategy (Unsplash with fallback)

**Data source:** `vehicles.json` includes an `images` array per vehicle with 3–6 `placehold.co` URLs (e.g., `https://placehold.co/800x600/1a1a2e/eaeaea?text=2025+Mazda+CX-5+Photo+1`). These are stored in the `PlaceholderImages` column during seeding and serve as the always-available fallback.

**Fallback chain (applied during `SeedData.cs`):**

1. If `UNSPLASH_ACCESS_KEY` is set: query `"{year} {make} {model}"` → `GET /search/photos?query={q}&per_page=1&orientation=landscape`
   - On success: set `ImageUrl = response.results[0].urls.regular`
   - On empty results: retry with `"{make} {model}"`
   - On second empty result: fall through to step 2
2. If Unsplash key is absent, call fails, or returns no results: set `ImageUrl = images[0]` from the vehicle's JSON `images` array (the `placehold.co` URL)

No additional frontend fallback logic needed — `ImageUrl` is always non-null after seeding.

**Result:** Without an Unsplash key the app still renders cleanly with labelled placeholder images. With a key it shows real car photography.

Unsplash API key: `UNSPLASH_ACCESS_KEY` environment variable (optional). If absent, seeding skips the Unsplash step entirely.

---

## Design System (Frontend)

- **Framework:** Tailwind CSS + shadcn/ui component library
- **Typography:** Inter (Google Fonts) — editorial, clean, widely used
- **Color palette:** White base, `slate-900` text, `slate-200` borders, `blue-600` accent (bid actions), `amber-500` for auction urgency (countdown, reserve status)
- **Card style:** White background, subtle `shadow-sm`, `rounded-xl`, no heavy borders
- **Spacing:** Generous — editorial feel through whitespace, not decoration

---

## Setup & Running

### Backend

```bash
cd backend
dotnet restore
# Optional: set UNSPLASH_ACCESS_KEY for real car photography (falls back to placehold.co without it)
# Optional: set ANTHROPIC_API_KEY for AI bot bidding (bots simply won't appear without it)
dotnet run
# API: http://localhost:5000
# Swagger: http://localhost:5000/swagger
# SQLite DB auto-created at: backend/auction.db
# Vehicles seeded from ../../data/vehicles.json on first run
```

### Frontend

```bash
cd frontend
npm install
npm run dev
# http://localhost:5173
```

---

## Verification

- [ ] `GET /api/vehicles` returns paginated results; filters reduce result set correctly
- [ ] `GET /api/vehicles/{id}` returns full vehicle detail with image URL
- [ ] `POST /api/vehicles/{id}/bids` with valid amount → 201, bid appears in feed
- [ ] `POST /api/vehicles/{id}/bids` with amount ≤ current bid → 400 with error message
- [ ] SignalR: open two browser tabs on the same vehicle detail page, place a bid on one, see it appear in real time on the other
- [ ] Bot bidding: after placing a bid, within ~3s a bot bid appears in the live feed
- [ ] Background bots: wait 30s with no action, observe autonomous bot bids appearing on inventory
- [ ] Inventory filters: filtering by make, grade, and price range returns expected subsets
- [ ] Unsplash images load on inventory cards and detail page; graceful fallback gradient on failure
- [ ] Mobile layout: inventory grid goes to 1-col, detail page stacks bid panel below specs
