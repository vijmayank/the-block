# Vehicle Auction Platform — End-to-End Test Guide

Each section maps to a phase in the implementation plan. Complete the phase, then run its E2E tests before moving to the next phase.

**Prerequisites for all phases:**
- Backend running: `cd backend/TheBlock.Api && dotnet run` → `http://localhost:5000`
- Frontend running (Phase 4+): `cd frontend && npm run dev` → `http://localhost:5173`

---

## Phase 1 — Backend Foundation

**Goal:** 200 vehicles seeded into SQLite, API returns paginated + filtered results.

### 1.1 Verify seeding

```bash
ls backend/TheBlock.Api/auction.db
```
Expected: file exists (created on first `dotnet run`).

```bash
sqlite3 backend/TheBlock.Api/auction.db "SELECT COUNT(*) FROM Vehicles;"
```
Expected: `200`

```bash
sqlite3 backend/TheBlock.Api/auction.db "SELECT Id, Make, Model, ImageUrl FROM Vehicles LIMIT 3;"
```
Expected: 3 rows with non-null values. `ImageUrl` will be a `placehold.co` URL if no Unsplash key was set.

### 1.2 Swagger endpoint list

Open `http://localhost:5000/swagger`

Expected: Two endpoints visible:
- `GET /api/vehicles`
- `GET /api/vehicles/{id}`

### 1.3 GET /api/vehicles — default pagination

In Swagger, click **GET /api/vehicles** → **Try it out** → **Execute** (no params).

Expected response:
```json
{
  "items": [ /* 20 vehicles */ ],
  "total": 200,
  "page": 1,
  "pageSize": 20
}
```

Verify `items` array has exactly 20 entries.

### 1.4 GET /api/vehicles — page 2

Set `page=2`, `pageSize=20`, Execute.

Expected: `"page": 2`, `"total": 200`, different 20 vehicles.

### 1.5 GET /api/vehicles — filter by make

Set `make=Toyota`, Execute.

Expected: all `items[*].make` equal `"Toyota"`, `total` < 200.

### 1.6 GET /api/vehicles — search

Set `search=Camry`, Execute.

Expected: all returned vehicles have `"Camry"` in their `model` field.

### 1.7 GET /api/vehicles/{id} — vehicle detail

Copy an `id` from the previous response. Call `GET /api/vehicles/{id}`.

Expected: full vehicle detail including `vin`, `conditionReport`, `damageNotes` array, `recentBids`.

### 1.8 GET /api/vehicles/{id} — not found

Call `GET /api/vehicles/does-not-exist`.

Expected: `404 Not Found`.

---

## Phase 2 — Bidding API

**Goal:** Bids persist across restarts, validation rejects bad amounts, `currentBidAmount` updates.

### 2.1 POST a valid bid

In Swagger, find a vehicle with `currentBidAmount` (e.g., `15000`). Note its `id`.

`POST /api/vehicles/{id}/bids`:
```json
{ "amount": 15500, "bidderName": "E2ETester" }
```

Expected: `201 Created`
```json
{ "id": 1, "amount": 15500, "bidderName": "E2ETester", "isBot": false, "placedAt": "..." }
```

### 2.2 Verify bid persisted

`GET /api/vehicles/{id}` on the same vehicle.

Expected: `currentBidAmount` is now `15500`, `bidCount` incremented by 1, `recentBids[0].bidderName` is `"E2ETester"`.

### 2.3 POST a bid that is too low

`POST /api/vehicles/{id}/bids`:
```json
{ "amount": 14000, "bidderName": "E2ETester" }
```

Expected: `400 Bad Request`
```json
{ "error": "Bid must be greater than current bid of $15,500" }
```

### 2.4 POST a bid equal to current

```json
{ "amount": 15500, "bidderName": "E2ETester" }
```

Expected: `400 Bad Request`.

### 2.5 Verify persistence across restart

Note the current bid on a vehicle. Stop the backend (`Ctrl+C`), restart it. Call `GET /api/vehicles/{id}`.

Expected: `currentBidAmount` still shows the bid placed before restart. (SQLite persisted it.)

### 2.6 GET /api/vehicles/{id}/bids

Place 3 more bids on the same vehicle (incrementing each time).

`GET /api/vehicles/{id}/bids`

Expected: list of bids, newest first, all 4 total bids present.

---

## Phase 3 — SignalR Real-Time

**Goal:** Two clients viewing the same vehicle see bids appear instantly without polling.

### 3.1 Open the SignalR test page

Navigate to `http://localhost:5000/signalr-test.html` in **two separate browser tabs** (or two different browsers).

### 3.2 Join a vehicle group in both tabs

In both tabs:
1. Paste a valid vehicle `id` into the input
2. Click **Join Auction**
3. Check the browser console — expected: `"Joined vehicle-{id}"`

### 3.3 Place a bid from Tab 1

In Tab 1, set amount to a value higher than `currentBidAmount`, enter a name, click **Bid**.

Expected in **Tab 2** (without any page interaction): the bid appears in the Live Feed list within 1 second.

### 3.4 Place a bid from Tab 2

Repeat from Tab 2. Verify Tab 1 shows the update.

### 3.5 Verify bid feed shows bot icon for bot bids (deferred — bots added in Phase 6)

Mark this test as pending until Phase 6 is complete.

---

## Phase 4 — Frontend Inventory Page

**Goal:** React app loads vehicle grid; search and filters reduce results correctly.

### 4.1 App loads

Open `http://localhost:5173`

Expected:
- "The Block" header visible
- Grid of vehicle cards loads (200 vehicles / 20 per page)
- Each card shows: image or placeholder, year/make/model, bid amount, bid count, province badge

### 4.2 Pagination

Click page **2**.

Expected: different 20 vehicles shown. Page 2 button highlighted.

### 4.3 Search by make

Type `"Toyota"` in the search box.

Expected: only Toyota vehicles shown, total count decreases.

### 4.4 Search by model

Clear the search, type `"F-150"`.

Expected: Ford F-150 listings shown.

### 4.5 Filter by make (checkbox)

Click a make checkbox in the left sidebar (e.g., "Honda").

Expected: only Honda vehicles shown. Unchecking restores all.

### 4.6 Filter by body style

Click "SUV" chip in Body Style filter.

Expected: only SUVs shown.

### 4.7 Filter by title status

Click "salvage" chip.

Expected: salvage-title vehicles shown. Count should be roughly 8% of 200 (~16 vehicles).

### 4.8 Sort — Price ↑

Select "Price ↑" from sort dropdown.

Expected: vehicle cards ordered from lowest bid to highest.

### 4.9 Sort — Best Condition

Select "Best Condition".

Expected: grade 5 vehicles appear first. Hover over the colored dot to confirm grade.

### 4.10 Responsive layout

Resize browser to ~375px width (mobile).

Expected: grid collapses to single column. Sidebar stacks below or hides gracefully.

### 4.11 Placeholder image fallback

Disable your network (or temporarily set an invalid Unsplash key and reseed). Reload the page.

Expected: cards show a grey gradient with text instead of a broken image icon.

---

## Phase 5 — Vehicle Detail + Bidding UI

**Goal:** Detail page shows full specs; placing a bid updates the live feed across tabs.

### 5.1 Navigate to detail page

Click any vehicle card.

Expected:
- URL changes to `/vehicles/{id}`
- Header shows vehicle year/make/model
- Hero image visible (or styled placeholder)
- Spec grid shows at least: Year, VIN, Odometer, Engine, Title Status, Location
- Condition grade bar shows correct grade
- Damage notes appear as amber pill tags (if any)

### 5.2 Back navigation

Click "← Back".

Expected: returns to inventory page with same scroll position / filters intact.

### 5.3 Bid panel — initial state

On the detail page, check the bid panel (right column on desktop).

Expected:
- Current bid amount shown in large font
- Bid count and time remaining shown
- "Your name" input is empty
- Amount input is pre-filled with `currentBidAmount + 100`
- "Place Bid" button is **disabled** (name is empty)

### 5.4 Bid panel — enable submit

Fill in "Your name" and verify "Place Bid" enables.

Clear the amount (set it to `currentBidAmount`).

Expected: "Place Bid" disables again (amount not greater than current bid).

### 5.5 Bid panel — validation error

Set amount to `1` (below current bid), click Place Bid (if somehow enabled via console).

Alternatively, submit via the API directly with a bad amount — confirm the UI shows the error message from the API response.

### 5.6 Place a valid bid

Enter your name, set amount to `currentBidAmount + 500`, click Place Bid.

Expected:
- Button shows "Placing bid…" briefly
- Bid appears at the top of the Live Bid Feed
- Current bid amount in the panel updates to the new value
- Bid count increments

### 5.7 Real-time update across tabs

Open the same vehicle detail page in a second tab. Place a bid from the first tab.

Expected: second tab shows the new bid in the Live Feed within 1 second, and the current bid amount updates — without refreshing.

### 5.8 Toast notification

Place a bid from Tab 1.

Expected: Tab 2 shows a toast notification: `"{bidderName} bid $X,XXX"` that disappears after ~4 seconds.

### 5.9 Image carousel (if multiple images)

For a vehicle with `placeholderImages` containing 3+ URLs (all do), check that dot indicators appear below the image and clicking a dot shows the next image.

---

## Phase 6 — Claude Haiku Bot Bidding

**Requires:** `ANTHROPIC_API_KEY` set in environment.

### 6.1 Start backend with Anthropic key

```bash
cd backend/TheBlock.Api
ANTHROPIC_API_KEY=your_real_key dotnet run
```

Confirm startup log shows no errors.

### 6.2 Reactive bot — places a counter-bid after human bid

1. Open a vehicle detail page
2. Place a bid (valid amount)
3. Watch the Live Bid Feed

Expected: within 1–3 seconds, a second bid appears in the feed from one of the bot names (`CarHunter_Mike`, `DealerBot_ON`, `BidMaster99`, `QuebecWheels`, `TorqueSeeker`, `NorthernBuyer`, `AutoArena_CA`), with the 🤖 icon.

### 6.3 Bot bid persists to database

After a bot bid appears, stop and restart the backend. Open the same vehicle detail page.

Expected: the bot bid is still in the bid history.

### 6.4 Autonomous bot — bids without human action

1. Load the inventory page
2. Wait 30–60 seconds without placing any bids
3. Refresh a vehicle detail page

Expected: `bidCount` has increased on one or more vehicles. Backend logs show `"Bot X bid $Y on Z"`.

### 6.5 Bots don't bid on bad deals

Note a vehicle with a very high `currentBidAmount` close to its `buyNowPrice` (if any). Place a bid. Observe whether the bot responds.

Expected: bots are less likely to counter-bid when the price is already near or above estimated market value. (This behavior is probabilistic — run a few times to observe the pattern.)

### 6.6 Graceful degradation — no Anthropic key

Stop the backend. Restart **without** the `ANTHROPIC_API_KEY`:

```bash
cd backend/TheBlock.Api && dotnet run
```

Place bids normally.

Expected:
- No bot bids appear
- No errors in the browser console
- Backend logs show `Warning` level: `"Haiku call skipped — no API key"`
- The bid feed shows only human bids
- All core features (place bid, SignalR real-time updates, bid history) work normally

### 6.7 Bot names rotate

Place 7+ bids on the same vehicle (incrementing each time). After each human bid, wait for the bot response.

Expected: different bot names appear (they rotate through the pool based on bid count modulo 7).

---

## Cross-Phase Regression Check

Run after completing all 6 phases:

| Test | Expected |
|---|---|
| `dotnet test` | All tests pass, 0 failures |
| `npm test` | All tests pass, 0 failures |
| Open inventory, filter, click vehicle | Full flow works end-to-end |
| Open two tabs, place bid | Real-time update visible in both |
| Bot bid appears after human bid | Bot name in feed with 🤖 icon |
| Restart backend | Bids survive, vehicles re-seeded only if DB deleted |
| Run without any API keys | App fully functional, no errors, no bot bids, placehold.co images |
