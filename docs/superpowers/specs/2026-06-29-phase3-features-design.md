# Phase 3 Feature Design — The Block Auction App

**Date:** 2026-06-29
**Branch:** feature/phase-3 (from main)
**Scope:** 6 new features layered on top of the Phase 1–2 backend and Phase 4–6 frontend

---

## Overview

Six features are added in this phase:

1. Enhanced search filters (fuel type, province, condition slider, price range, title status)
2. Multiple images per listing (carousel in detail, photo count badge in cards)
3. List / grid view toggle with localStorage persistence
4. "Reserve Not Met" badge on cards and detail page
5. Global bot bid toast notifications (app-wide, stacking)
6. Persistent bot targeting on user-bid vehicles

---

## Feature 1 — Enhanced Search Filters

### Backend

**`VehicleQueryParameters`** gains two new list params:
```csharp
public List<string>? FuelTypes { get; set; }
public List<string>? Provinces { get; set; }
```

**`VehicleService.GetVehiclesAsync`** adds two new filter clauses after the existing ones:
```csharp
if (p.FuelTypes is { Count: > 0 })
    query = query.Where(v => p.FuelTypes.Contains(v.FuelType));
if (p.Provinces is { Count: > 0 })
    query = query.Where(v => p.Provinces.Contains(v.Province));
```

No schema/migration changes — `FuelType` and `Province` already exist on the `Vehicle` model.

### Frontend

**`VehicleFilters` type** gains:
```typescript
fuelTypes?: string[]
provinces?: string[]
```
(`minPrice` and `maxPrice` already exist in the type and are already sent by `api.ts`.)

**`api.ts`** sends the new params as repeated query params (same pattern as `makes`):
```typescript
filters.fuelTypes?.forEach(f => params.append('fuelTypes', f))
filters.provinces?.forEach(p => params.append('provinces', p))
```

**`FilterSidebar`** is rewritten with collapsible sections. Each section has a chevron toggle (open by default). New sections added:

| Section | Control | Values |
|---------|---------|--------|
| Fuel Type | Checkboxes | Gasoline, Diesel, Electric, Hybrid, Plug-in Hybrid |
| Province | Checkboxes | AB, BC, MB, NB, NL, NS, ON, PE, QC, SK, NT, NU, YT |
| Condition | Single slider 1–5 | Labels: Poor (1), Fair (2), Good (3), Excellent (4–5) |
| Price Range | Dual-handle slider | $0 – $200 000 CAD; step $500 |
| Title Status | Checkboxes | clean, rebuilt, salvage, lien, missing |

Existing groups (Make, Body Style) get collapsible wrappers for consistency. Title Status is converted from pill buttons to checkboxes.

The dual-range price slider uses shadcn/ui `Slider` with two thumbs (`value={[min, max]}`). It is added to the project via `npx shadcn@latest add slider`. The Condition slider is the existing `<input type="range">` unchanged in behaviour, with label text added.

All filter changes reset `page` to 1 on change.

---

## Feature 2 — Multiple Images Per Listing

### Backend

**`SeedData`** changes `TryUnsplashAsync` to request `per_page=5` instead of 1. Returns all URLs. The first result becomes `ImageUrl`; the remaining results are stored in `PlaceholderImages` (JSON array). If Unsplash returns fewer than 2 results, the existing placeholder fallback fills in.

`PlaceholderImages` already exists on `Vehicle` as a `string` (serialised JSON `[]`). No model or migration changes.

**`VehicleListDto`** gains:
```csharp
public decimal? ReservePrice { get; set; }
public int ImageCount { get; set; }
public List<string> PlaceholderImages { get; set; } = new();
```

`VehicleService` maps:
```csharp
ReservePrice = v.ReservePrice,
ImageCount = (v.ImageUrl != null ? 1 : 0) +
             (JsonSerializer.Deserialize<List<string>>(v.PlaceholderImages) ?? new()).Count,
PlaceholderImages = JsonSerializer.Deserialize<List<string>>(v.PlaceholderImages) ?? new(),
```

### Frontend

**`VehicleListItem` type** gains:
```typescript
reservePrice?: number
imageCount: number
placeholderImages: string[]
```

**`VehicleCard`** shows a `📷 N` badge (semi-transparent dark pill, bottom-right of image) when `vehicle.imageCount > 1`.

**`VehicleDetailPage`** image array:
```typescript
const images = [vehicle.imageUrl, ...vehicle.placeholderImages].filter(Boolean) as string[]
```
(Previously used one OR the other — this now combines them.)

**`ImageCarousel`** gains visible prev/next arrow buttons (`←` / `→`) overlaid on the image sides, in addition to the existing dot indicators. Keyboard arrow keys also advance the carousel.

> **Note:** Existing seeded data will not have multiple images until `auction.db` is deleted and the server re-seeds.

---

## Feature 3 — List / Grid View Toggle

### Frontend only

**`InventoryPage`** gains a view-mode state:
```typescript
const [viewMode, setViewMode] = useState<'grid' | 'list'>(() =>
  (localStorage.getItem('the-block:viewMode') as 'grid' | 'list') ?? 'grid'
)
```

Toggle buttons live in the inventory header row (right side), using icon buttons (grid icon / list icon from `lucide-react`). On click, the new value is written to `localStorage` and state is updated.

**Grid view** — existing 3-col `VehicleCard` grid, unchanged.

**List view** — new `VehicleListRow` component: horizontal card, image on the left (160 px fixed width), vehicle details and badges on the right. Same click-to-detail navigation, same badges as `VehicleCard`.

Both views render the same `VehicleListItem` data; no API changes.

---

## Feature 4 — "Reserve Not Met" Badge

### Logic

`reservePrice` is now included in `VehicleListDto` (Feature 2). The badge shows when:
```typescript
vehicle.reservePrice != null && vehicle.currentBidAmount < vehicle.reservePrice
```

### Placement

- **`VehicleCard`** (grid view): amber pill badge overlaid on the image (top-left corner), text "Reserve Not Met"
- **`VehicleListRow`** (list view): same amber pill badge inline with the other metadata badges
- **`VehicleDetailPage`** BidPanel: amber banner above the current bid price when reserve not met; disappears once the reserve is exceeded (reactive via SignalR `BidPlaced` event updating `vehicle.currentBidAmount`)

---

## Feature 5 — Global Bot Bid Toast Notifications

### Backend

**`BidPlacedEvent`** gains `VehicleName`:
```csharp
public record BidPlacedEvent(
    string VehicleId, int BidId, decimal Amount, string BidderName,
    bool IsBot, int BidCount, DateTime PlacedAt, string VehicleName = "");
```

`BotBiddingService.TryBotBidAsync` sets `VehicleName = $"{vehicle.Year} {vehicle.Make} {vehicle.Model}"` when constructing the event.

**`BidHub`** gains:
```csharp
public async Task JoinGlobalBotFeed()
    => await Groups.AddToGroupAsync(Context.ConnectionId, "global-bot-bids");

public async Task LeaveGlobalBotFeed()
    => await Groups.RemoveFromGroupAsync(Context.ConnectionId, "global-bot-bids");
```

**`BotBiddingService.TryBotBidAsync`** broadcasts to the global group after the vehicle-specific broadcast:
```csharp
await hub.Clients.Group("global-bot-bids").SendAsync("BotBidPlaced", evt);
```

### Frontend

**`useGlobalBotFeed(onBotBid)`** hook: creates its own SignalR connection to `/hubs/bid`, calls `JoinGlobalBotFeed()` on connect and on reconnect, listens for `BotBidPlaced`, forwards to the callback. Runs once at App level (not per-page).

**`ToastProvider` + `useToast` hook**: React context. State is `{ id: string; message: string; type: 'bot' | 'info' }[]`. `addToast` pushes a new entry; a `setTimeout` of 4 000 ms removes it by id.

**`Toast` component**: fixed `top-4 right-4` stack, `flex-col gap-2`, max 5 toasts. Each toast: `bg-slate-900 text-white`, rounded, shadow, fade-in animation, 🤖 prefix for bot type.

**`App.tsx`**: wraps `<Routes>` with `<ToastProvider>`. Calls `useGlobalBotFeed` and `useToast`; on bot bid: `addToast(`🤖 ${evt.bidderName} bid $${evt.amount.toLocaleString()} on ${evt.vehicleName}`, 'bot')`.

**`VehicleDetailPage`**: removes its existing simple `toast` state and `setToast` / `setTimeout` logic. Bot bids on the current vehicle still appear via the global feed. The bid panel and bid feed still update live via `useBidHub`.

---

## Feature 6 — Persistent Bot Targeting

### Backend

**`IBotBiddingService`** gains:
```csharp
void AddTargetedVehicle(string vehicleId);
```

**`BotBiddingService`** maintains:
```csharp
private readonly ConcurrentDictionary<string, bool> _targetedVehicleIds = new();

public void AddTargetedVehicle(string vehicleId)
    => _targetedVehicleIds.TryAdd(vehicleId, true);
```

**`RunAutonomousAsync`** always processes all targeted vehicles first, then appends up to 3 random vehicles (excluding already-targeted ones):
```csharp
var targeted = _targetedVehicleIds.Keys.ToList();
var targetedVehicles = await ctx.Vehicles
    .Where(v => targeted.Contains(v.Id) && v.AuctionEnd > now)
    .ToListAsync();

var random = (await ctx.Vehicles
    .Where(v => !targeted.Contains(v.Id) && v.AuctionEnd > now && v.BidCount < 10)
    .ToListAsync())
    .OrderBy(_ => Random.Shared.Next())
    .Take(3)
    .ToList();

var vehicles = targetedVehicles.Concat(random).ToList();
```

**`TriggerReactiveAsync`** delay increases to 3–10 s (was 1–3 s) to feel more realistic:
```csharp
await Task.Delay(Random.Shared.Next(3000, 10000));
```

**`BidsController.PlaceBid`** calls `botBidding.AddTargetedVehicle(vehicleId)` immediately after saving the human bid (before the fire-and-forget `TriggerReactiveAsync`).

Targeting persists for the lifetime of the server process (singleton service). No DB persistence is required — "remainder of the session" is satisfied by in-memory state.

---

## Files Changed Summary

### Backend
| File | Change |
|------|--------|
| `DTOs/VehicleQueryParameters.cs` | Add `FuelTypes`, `Provinces` |
| `DTOs/VehicleListDto.cs` | Add `ReservePrice`, `ImageCount`, `PlaceholderImages` |
| `Models/BidPlacedEvent.cs` (or inline record) | Add `VehicleName` |
| `Services/VehicleService.cs` | Fuel/province filtering; map new DTO fields |
| `Services/IBotBiddingService.cs` | Add `AddTargetedVehicle` |
| `Services/BotBiddingService.cs` | Targeting set; updated autonomous cycle; global group broadcast; 3–10 s delay |
| `Controllers/BidsController.cs` | Call `AddTargetedVehicle` on human bid |
| `Hubs/BidHub.cs` | Add `JoinGlobalBotFeed` / `LeaveGlobalBotFeed` |
| `Data/SeedData.cs` | Fetch `per_page=5`, store extras in `PlaceholderImages` |

### Frontend
| File | Change |
|------|--------|
| `types/index.ts` | `VehicleListItem` + `VehicleFilters` + `BidPlacedEvent` additions |
| `lib/api.ts` | Send `fuelTypes`, `provinces` |
| `components/FilterSidebar.tsx` | Full rewrite — collapsible sections, new filters |
| `components/VehicleCard.tsx` | Photo count badge, reserve badge |
| `components/VehicleListRow.tsx` | New horizontal list item component |
| `components/ImageCarousel.tsx` | Prev/next arrows, keyboard nav |
| `components/Toast.tsx` | New stacking toast component |
| `components/ToastProvider.tsx` | New React context provider |
| `hooks/useGlobalBotFeed.ts` | New SignalR global bot feed hook |
| `hooks/useToast.ts` | New hook to consume toast context |
| `pages/InventoryPage.tsx` | Grid/list toggle, localStorage, render VehicleListRow |
| `pages/VehicleDetailPage.tsx` | Combined image array, remove inline toast, reserve badge in BidPanel |
| `App.tsx` | Wrap with ToastProvider, connect global bot feed |

---

## Test Coverage

Existing tests must continue to pass without modification. New unit tests:

| Test | File |
|------|------|
| `GetVehiclesAsync` filters by `FuelTypes` | `VehiclesControllerTests.cs` |
| `GetVehiclesAsync` filters by `Provinces` | `VehiclesControllerTests.cs` |
| `VehicleListDto` includes `ReservePrice` and `ImageCount` | `VehiclesControllerTests.cs` |
| `AddTargetedVehicle` causes autonomous cycle to include that vehicle | `BotBiddingServiceTests.cs` |
| `useGlobalBotFeed` calls `JoinGlobalBotFeed` on connect | `useGlobalBotFeed.test.ts` |
| Toast appears and auto-dismisses after 4 s | `ToastProvider.test.tsx` |

---

## Notes

- **DB re-seed required** for multi-image data: delete `backend/auction.db` before running the server after seeding changes.
- `VehicleName` is added to `BidPlacedEvent` with a default value of `""`. `BidsController` (human bids) does not need to set it — human bid events go to vehicle-specific groups only, not the global feed. No breaking changes.
- `BidPlacedEvent` is currently an inline record in `TheBlock.Api.Hubs` namespace — the `VehicleName` field is added there.
- shadcn/ui `Slider` component must be added: `npx shadcn@latest add slider` in the `frontend/` directory before implementing the price range filter.
- Toast animations use `animate-in fade-in` (Tailwind CSS animate plugin, already used in the existing codebase).
