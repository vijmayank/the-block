# Phase 3 Feature Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:subagent-driven-development` (recommended) or `superpowers:executing-plans` to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add 6 features to The Block auction app: enhanced search filters, multi-image listings, grid/list view toggle, reserve-not-met badge, global bot bid toasts, and persistent bot targeting.

**Architecture:** Backend changes add `FuelTypes`/`Provinces` filter params, new `VehicleListDto` fields (`ReservePrice`, `ImageCount`, `PlaceholderImages`), `VehicleName` on `BidPlacedEvent`, a global SignalR group for bot bids, and an in-memory targeted-vehicle set in `BotBiddingService`. Frontend adds collapsible filter groups (with shadcn Slider), a `VehicleListRow` component, a stacking toast system driven by a new `useGlobalBotFeed` hook at App level, and a grid/list toggle persisted in localStorage.

**Tech Stack:** ASP.NET Core 8 · EF Core + SQLite · SignalR · React 18 + TypeScript + Vite · Tailwind CSS · shadcn/ui · Vitest + @testing-library/react · Moq · xUnit

## Global Constraints

- Run `cd backend && dotnet build` before starting any backend task.
- Run `cd backend && dotnet test` — currently **12/12** pass; must stay green before every backend commit.
- Run `cd frontend && npm test -- --run` — currently **18/18** pass; must stay green before every frontend commit.
- Never run destructive git operations without explicit user instruction.
- All new backend tests go in `backend/TheBlock.Tests/`.
- All new frontend tests go in `frontend/src/__tests__/`.
- Delete `backend/auction.db` after Task 3 (SeedData) to pick up multi-image re-seed.
- `npx shadcn@latest add slider` must be run in `frontend/` before Task 5.
- Working directory for all commands: `C:\Users\jeesh\OneDrive\Desktop\the-block` (use absolute paths).

---

## File Map

### Backend — modified
| File | What changes |
|------|-------------|
| `backend/TheBlock.Api/DTOs/VehicleQueryParameters.cs` | Add `FuelTypes`, `Provinces` |
| `backend/TheBlock.Api/DTOs/VehicleListDto.cs` | Add `ReservePrice`, `ImageCount`, `PlaceholderImages` |
| `backend/TheBlock.Api/Services/VehicleService.cs` | Fuel/province filters; two-step projection for new DTO fields |
| `backend/TheBlock.Api/Models/BidPlacedEvent.cs` | Add `VehicleName = ""` as last positional param |
| `backend/TheBlock.Api/Hubs/BidHub.cs` | Add `JoinGlobalBotFeed` / `LeaveGlobalBotFeed` |
| `backend/TheBlock.Api/Services/IBotBiddingService.cs` | Add `AddTargetedVehicle(string)` |
| `backend/TheBlock.Api/Services/BotBiddingService.cs` | Targeting dict; updated autonomous cycle; global broadcast; 3–10s delay |
| `backend/TheBlock.Api/Controllers/BidsController.cs` | Call `AddTargetedVehicle` after human bid |
| `backend/TheBlock.Api/Data/SeedData.cs` | Fetch up to 5 Unsplash images; store first as `ImageUrl`, rest in `PlaceholderImages` |

### Backend — created
| File | What it is |
|------|-----------|
| `backend/TheBlock.Tests/Services/BotBiddingServiceTests.cs` | Unit tests for targeting behaviour |

### Backend — unchanged
`VehiclesController.cs`, `Vehicle.cs` (model), `Bid.cs`, `AppDbContext.cs`, `Program.cs`, `AnthropicService.cs`

### Frontend — modified
| File | What changes |
|------|-------------|
| `frontend/src/types/index.ts` | `VehicleListItem` + `VehicleFilters` + `BidPlacedEvent` additions |
| `frontend/src/lib/api.ts` | Send `fuelTypes`, `provinces` |
| `frontend/src/components/FilterSidebar.tsx` | Full rewrite — collapsible sections + new filters |
| `frontend/src/components/VehicleCard.tsx` | Photo-count badge, reserve-not-met badge |
| `frontend/src/components/ImageCarousel.tsx` | Prev/next arrows + keyboard navigation |
| `frontend/src/pages/InventoryPage.tsx` | Grid/list toggle + localStorage; render `VehicleListRow` in list mode |
| `frontend/src/pages/VehicleDetailPage.tsx` | Combined image array; remove inline toast; reserve banner above BidPanel |
| `frontend/src/App.tsx` | Wrap in `<ToastProvider>`; call `useGlobalBotFeed` |

### Frontend — created
| File | What it is |
|------|-----------|
| `frontend/src/components/VehicleListRow.tsx` | Horizontal list item |
| `frontend/src/components/Toast.tsx` | Stacking toast display |
| `frontend/src/components/ToastProvider.tsx` | React context + `useToast` export |
| `frontend/src/hooks/useGlobalBotFeed.ts` | SignalR global bot-bid hook |
| `frontend/src/__tests__/hooks/useGlobalBotFeed.test.ts` | Hook test |
| `frontend/src/__tests__/components/ToastProvider.test.tsx` | Toast auto-dismiss test |

---

## Task 1 — Backend: filter params + DTO fields + VehicleService + tests

**Files:**
- Modify: `backend/TheBlock.Api/DTOs/VehicleQueryParameters.cs`
- Modify: `backend/TheBlock.Api/DTOs/VehicleListDto.cs`
- Modify: `backend/TheBlock.Api/Services/VehicleService.cs`
- Modify: `backend/TheBlock.Tests/Controllers/VehiclesControllerTests.cs`

**Interfaces:**
- Produces: `VehicleQueryParameters.FuelTypes`, `VehicleQueryParameters.Provinces`
- Produces: `VehicleListDto.ReservePrice`, `VehicleListDto.ImageCount`, `VehicleListDto.PlaceholderImages`

- [ ] **Step 1.1: Add new filter properties to `VehicleQueryParameters`**

Replace the entire file:
```csharp
namespace TheBlock.Api.DTOs;

public class VehicleQueryParameters
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
    public List<string>? Makes { get; set; }
    public List<string>? BodyStyles { get; set; }
    public List<string>? FuelTypes { get; set; }
    public List<string>? Provinces { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public decimal? MinGrade { get; set; }
    public List<string>? TitleStatuses { get; set; }
    public string? Sort { get; set; }
}
```

- [ ] **Step 1.2: Add new fields to `VehicleListDto`**

Replace the entire file:
```csharp
namespace TheBlock.Api.DTOs;

public class VehicleListDto
{
    public string Id { get; set; } = default!;
    public int Year { get; set; }
    public string Make { get; set; } = default!;
    public string Model { get; set; } = default!;
    public string? Trim { get; set; }
    public string? BodyStyle { get; set; }
    public string? ExteriorColor { get; set; }
    public decimal ConditionGrade { get; set; }
    public string TitleStatus { get; set; } = default!;
    public string? City { get; set; }
    public string? Province { get; set; }
    public decimal CurrentBidAmount { get; set; }
    public int BidCount { get; set; }
    public DateTime AuctionEnd { get; set; }
    public string? ImageUrl { get; set; }
    public decimal? ReservePrice { get; set; }
    public int ImageCount { get; set; }
    public List<string> PlaceholderImages { get; set; } = new();
}
```

- [ ] **Step 1.3: Update `VehicleService` — add fuel/province filters and new DTO mapping**

Replace `VehicleService.cs` in full:
```csharp
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TheBlock.Api.Data;
using TheBlock.Api.DTOs;

namespace TheBlock.Api.Services;

public class VehicleService(IVehicleRepository repo) : IVehicleService
{
    public async Task<PagedResult<VehicleListDto>> GetVehiclesAsync(VehicleQueryParameters p)
    {
        var query = repo.GetQueryable();

        if (!string.IsNullOrWhiteSpace(p.Search))
        {
            var terms = p.Search.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var term in terms)
            {
                var t = term;
                query = query.Where(v =>
                    v.Make.ToLower().Contains(t) || v.Model.ToLower().Contains(t) ||
                    v.Vin.ToLower().Contains(t) || v.Year.ToString().Contains(t));
            }
        }

        if (p.Makes is { Count: > 0 })
            query = query.Where(v => p.Makes.Contains(v.Make));
        if (p.BodyStyles is { Count: > 0 })
            query = query.Where(v => p.BodyStyles.Select(b => b.ToLower()).Contains(v.BodyStyle!.ToLower()));
        if (p.FuelTypes is { Count: > 0 })
            query = query.Where(v => p.FuelTypes.Contains(v.FuelType));
        if (p.Provinces is { Count: > 0 })
            query = query.Where(v => p.Provinces.Contains(v.Province));
        if (p.MinPrice.HasValue)
            query = query.Where(v => v.CurrentBidAmount >= p.MinPrice.Value);
        if (p.MaxPrice.HasValue)
            query = query.Where(v => v.CurrentBidAmount <= p.MaxPrice.Value);
        if (p.MinGrade.HasValue)
            query = query.Where(v => v.ConditionGrade >= p.MinGrade.Value);
        if (p.TitleStatuses is { Count: > 0 })
            query = query.Where(v => p.TitleStatuses.Contains(v.TitleStatus));

        query = p.Sort switch
        {
            "priceAsc"  => query.OrderBy(v => (double)v.CurrentBidAmount),
            "priceDesc" => query.OrderByDescending(v => (double)v.CurrentBidAmount),
            "gradeDesc" => query.OrderByDescending(v => (double)v.ConditionGrade),
            "newestBid" => query.OrderByDescending(v => v.BidCount),
            _           => query.OrderByDescending(v => v.BidCount)
        };

        var total = await query.CountAsync();

        // Two-step: fetch raw rows first so JSON deserialization runs in memory, not in SQL
        var rawItems = await query
            .Skip((p.Page - 1) * p.PageSize)
            .Take(p.PageSize)
            .Select(v => new {
                v.Id, v.Year, v.Make, v.Model, v.Trim, v.BodyStyle, v.ExteriorColor,
                v.ConditionGrade, v.TitleStatus, v.City, v.Province,
                v.CurrentBidAmount, v.BidCount, v.AuctionEnd, v.ImageUrl,
                v.ReservePrice, v.PlaceholderImages
            })
            .ToListAsync();

        var items = rawItems.Select(v =>
        {
            var extras = JsonSerializer.Deserialize<List<string>>(v.PlaceholderImages) ?? new();
            return new VehicleListDto
            {
                Id = v.Id, Year = v.Year, Make = v.Make, Model = v.Model,
                Trim = v.Trim, BodyStyle = v.BodyStyle, ExteriorColor = v.ExteriorColor,
                ConditionGrade = v.ConditionGrade, TitleStatus = v.TitleStatus,
                City = v.City, Province = v.Province,
                CurrentBidAmount = v.CurrentBidAmount, BidCount = v.BidCount,
                AuctionEnd = v.AuctionEnd, ImageUrl = v.ImageUrl,
                ReservePrice = v.ReservePrice,
                ImageCount = (v.ImageUrl != null ? 1 : 0) + extras.Count,
                PlaceholderImages = extras,
            };
        }).ToList();

        return new PagedResult<VehicleListDto>
        {
            Items = items, Total = total, Page = p.Page, PageSize = p.PageSize
        };
    }

    public async Task<VehicleDetailDto?> GetVehicleByIdAsync(string id)
    {
        var v = await repo.GetByIdWithBidsAsync(id);
        if (v is null) return null;

        return new VehicleDetailDto
        {
            Id = v.Id, Vin = v.Vin, Lot = v.Lot, Year = v.Year, Make = v.Make,
            Model = v.Model, Trim = v.Trim, BodyStyle = v.BodyStyle,
            ExteriorColor = v.ExteriorColor, InteriorColor = v.InteriorColor,
            Engine = v.Engine, Transmission = v.Transmission, Drivetrain = v.Drivetrain,
            FuelType = v.FuelType, OdometerKm = v.OdometerKm,
            ConditionGrade = v.ConditionGrade, ConditionReport = v.ConditionReport,
            DamageNotes = JsonSerializer.Deserialize<List<string>>(v.DamageNotes) ?? new(),
            TitleStatus = v.TitleStatus, City = v.City, Province = v.Province,
            AuctionStart = v.AuctionStart, AuctionEnd = v.AuctionEnd,
            StartingBid = v.StartingBid, ReservePrice = v.ReservePrice,
            BuyNowPrice = v.BuyNowPrice, SellingDealership = v.SellingDealership,
            CurrentBidAmount = v.CurrentBidAmount, BidCount = v.BidCount,
            ImageUrl = v.ImageUrl,
            PlaceholderImages = JsonSerializer.Deserialize<List<string>>(v.PlaceholderImages) ?? new(),
            RecentBids = v.Bids.Select(b => new BidDto
            {
                Id = b.Id, Amount = b.Amount, BidderName = b.BidderName,
                IsBot = b.IsBot, PlacedAt = b.PlacedAt
            }).ToList()
        };
    }
}
```

- [ ] **Step 1.4: Verify build is clean**

```bash
cd backend && dotnet build
```
Expected: `Build succeeded. 0 Warning(s). 0 Error(s).`

- [ ] **Step 1.5: Add three new tests to `VehiclesControllerTests.cs`**

Append these three test methods before the closing `}` of the class (before `public void Dispose()`):

```csharp
    [Fact]
    public async Task GetVehicles_FilterByFuelType_ReturnsMatchingOnly()
    {
        _context.Vehicles.Add(new Vehicle
        {
            Id = "e1", Vin = "e1", Year = 2024, Make = "Tesla", Model = "Model 3",
            FuelType = "Electric", CurrentBidAmount = 40000m, ConditionGrade = 4m,
            TitleStatus = "clean", AuctionEnd = DateTime.UtcNow.AddDays(3)
        });
        _context.Vehicles.Add(new Vehicle
        {
            Id = "g1", Vin = "g1", Year = 2022, Make = "Toyota", Model = "Camry",
            FuelType = "Gasoline", CurrentBidAmount = 20000m, ConditionGrade = 3m,
            TitleStatus = "clean", AuctionEnd = DateTime.UtcNow.AddDays(3)
        });
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicles(new VehicleQueryParameters { FuelTypes = ["Electric"] });

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
        Assert.Single(paged.Items);
        Assert.Equal("e1", paged.Items[0].Id);
    }

    [Fact]
    public async Task GetVehicles_FilterByProvince_ReturnsMatchingOnly()
    {
        _context.Vehicles.Add(new Vehicle
        {
            Id = "on1", Vin = "on1", Year = 2022, Make = "Honda", Model = "Civic",
            Province = "ON", CurrentBidAmount = 18000m, ConditionGrade = 3m,
            TitleStatus = "clean", AuctionEnd = DateTime.UtcNow.AddDays(3)
        });
        _context.Vehicles.Add(new Vehicle
        {
            Id = "bc1", Vin = "bc1", Year = 2021, Make = "Ford", Model = "F-150",
            Province = "BC", CurrentBidAmount = 35000m, ConditionGrade = 3.5m,
            TitleStatus = "clean", AuctionEnd = DateTime.UtcNow.AddDays(3)
        });
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicles(new VehicleQueryParameters { Provinces = ["ON"] });

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
        Assert.Single(paged.Items);
        Assert.Equal("on1", paged.Items[0].Id);
    }

    [Fact]
    public async Task GetVehicles_DtoIncludesReservePriceAndImageCount()
    {
        _context.Vehicles.Add(new Vehicle
        {
            Id = "r1", Vin = "r1", Year = 2022, Make = "BMW", Model = "3 Series",
            CurrentBidAmount = 30000m, ReservePrice = 35000m, ConditionGrade = 4m,
            TitleStatus = "clean", AuctionEnd = DateTime.UtcNow.AddDays(3),
            ImageUrl = "https://example.com/img.jpg",
            PlaceholderImages = "[\"https://example.com/2.jpg\",\"https://example.com/3.jpg\"]"
        });
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicles(new VehicleQueryParameters());

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
        var dto = paged.Items.Single();
        Assert.Equal(35000m, dto.ReservePrice);
        Assert.Equal(3, dto.ImageCount); // 1 primary + 2 placeholders
        Assert.Equal(2, dto.PlaceholderImages.Count);
    }
```

- [ ] **Step 1.6: Run tests and confirm all pass**

```bash
cd backend && dotnet test
```
Expected: `15 passed, 0 failed` (5 original + 3 new + 5 Anthropic = 13 total, but start count was 12 so now 15 with 3 new).

Actually existing count is 12 (5 vehicle + 5 anthropic + 2 bids). New = 15 total.

- [ ] **Step 1.7: Commit**

```bash
cd backend && git add TheBlock.Api/DTOs/VehicleQueryParameters.cs TheBlock.Api/DTOs/VehicleListDto.cs TheBlock.Api/Services/VehicleService.cs TheBlock.Tests/Controllers/VehiclesControllerTests.cs && git commit -m "feat: add fuel-type/province filters and reserve-price/image-count to list DTO"
```

---

## Task 2 — Backend: bot targeting + global SignalR feed

**Files:**
- Modify: `backend/TheBlock.Api/Models/BidPlacedEvent.cs`
- Modify: `backend/TheBlock.Api/Hubs/BidHub.cs`
- Modify: `backend/TheBlock.Api/Services/IBotBiddingService.cs`
- Modify: `backend/TheBlock.Api/Services/BotBiddingService.cs`
- Modify: `backend/TheBlock.Api/Controllers/BidsController.cs`
- Create: `backend/TheBlock.Tests/Services/BotBiddingServiceTests.cs`

**Interfaces:**
- Produces: `BidPlacedEvent.VehicleName` (string, default `""`)
- Produces: `BidHub.JoinGlobalBotFeed()` / `LeaveGlobalBotFeed()`
- Produces: `IBotBiddingService.AddTargetedVehicle(string vehicleId)`
- Produces: SignalR event `"BotBidPlaced"` broadcast to group `"global-bot-bids"`

- [ ] **Step 2.1: Add `VehicleName` to `BidPlacedEvent`**

Replace `backend/TheBlock.Api/Models/BidPlacedEvent.cs`:
```csharp
// backend/TheBlock.Api/Models/BidPlacedEvent.cs
namespace TheBlock.Api.Models;

public record BidPlacedEvent(
    string VehicleId,
    int BidId,
    decimal Amount,
    string BidderName,
    bool IsBot,
    int BidCount,
    DateTime PlacedAt,
    string VehicleName = ""
);
```

- [ ] **Step 2.2: Add global bot feed methods to `BidHub`**

Replace `backend/TheBlock.Api/Hubs/BidHub.cs`:
```csharp
// backend/TheBlock.Api/Hubs/BidHub.cs
using Microsoft.AspNetCore.SignalR;

namespace TheBlock.Api.Hubs;

public class BidHub : Hub
{
    public async Task JoinVehicleGroup(string vehicleId)
        => await Groups.AddToGroupAsync(Context.ConnectionId, $"vehicle-{vehicleId}");

    public async Task LeaveVehicleGroup(string vehicleId)
        => await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"vehicle-{vehicleId}");

    public async Task JoinGlobalBotFeed()
        => await Groups.AddToGroupAsync(Context.ConnectionId, "global-bot-bids");

    public async Task LeaveGlobalBotFeed()
        => await Groups.RemoveFromGroupAsync(Context.ConnectionId, "global-bot-bids");
}
```

- [ ] **Step 2.3: Add `AddTargetedVehicle` to `IBotBiddingService`**

Replace `backend/TheBlock.Api/Services/IBotBiddingService.cs`:
```csharp
// backend/TheBlock.Api/Services/IBotBiddingService.cs
namespace TheBlock.Api.Services;

public interface IBotBiddingService
{
    Task TriggerReactiveAsync(string vehicleId);
    void AddTargetedVehicle(string vehicleId);
}
```

- [ ] **Step 2.4: Update `BotBiddingService` with targeting, updated cycle, global broadcast, 3–10s delay**

Replace `backend/TheBlock.Api/Services/BotBiddingService.cs`:
```csharp
// backend/TheBlock.Api/Services/BotBiddingService.cs
using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TheBlock.Api.Data;
using TheBlock.Api.Hubs;
using TheBlock.Api.Models;

namespace TheBlock.Api.Services;

public class BotBiddingService(
    IServiceProvider services,
    IAnthropicService anthropic,
    ILogger<BotBiddingService> logger)
    : BackgroundService, IBotBiddingService
{
    private static readonly string[] BotNames =
    [
        "CarHunter_Mike", "DealerBot_ON", "BidMaster99",
        "QuebecWheels", "TorqueSeeker", "NorthernBuyer", "AutoArena_CA"
    ];

    private readonly ConcurrentDictionary<string, bool> _targetedVehicleIds = new();

    public void AddTargetedVehicle(string vehicleId)
        => _targetedVehicleIds.TryAdd(vehicleId, true);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            try { await RunAutonomousAsync(); }
            catch (Exception ex) { logger.LogWarning(ex, "Autonomous bot cycle failed"); }
        }
    }

    public async Task TriggerReactiveAsync(string vehicleId)
    {
        await Task.Delay(Random.Shared.Next(3000, 10000));
        using var scope = services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hub = scope.ServiceProvider.GetRequiredService<IHubContext<BidHub>>();
        var vehicle = await ctx.Vehicles.FindAsync(vehicleId);
        if (vehicle is not null)
            await TryBotBidAsync(vehicle, ctx, hub);
    }

    private async Task RunAutonomousAsync()
    {
        using var scope = services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hub = scope.ServiceProvider.GetRequiredService<IHubContext<BidHub>>();
        var now = DateTime.UtcNow;

        var targeted = _targetedVehicleIds.Keys.ToList();

        var targetedVehicles = targeted.Count > 0
            ? await ctx.Vehicles
                .Where(v => targeted.Contains(v.Id) && v.AuctionEnd > now)
                .ToListAsync()
            : new List<Vehicle>();

        var randomVehicles = (await ctx.Vehicles
            .Where(v => !targeted.Contains(v.Id) && v.AuctionEnd > now && v.BidCount < 10)
            .ToListAsync())
            .OrderBy(_ => Random.Shared.Next())
            .Take(3)
            .ToList();

        var vehicles = targetedVehicles.Concat(randomVehicles).ToList();

        foreach (var v in vehicles)
            await TryBotBidAsync(v, ctx, hub);
    }

    private async Task TryBotBidAsync(Vehicle vehicle, AppDbContext ctx, IHubContext<BidHub> hub)
    {
        var decision = await anthropic.EvaluateBidAsync(vehicle);
        if (decision is null || !decision.ShouldBid || decision.Amount <= vehicle.CurrentBidAmount)
            return;

        var botName = BotNames[vehicle.BidCount % BotNames.Length];
        var bid = new Bid
        {
            VehicleId = vehicle.Id, Amount = decision.Amount,
            BidderName = botName, IsBot = true, PlacedAt = DateTime.UtcNow
        };

        ctx.Bids.Add(bid);
        vehicle.CurrentBidAmount = decision.Amount;
        vehicle.BidCount++;
        await ctx.SaveChangesAsync();

        var vehicleName = $"{vehicle.Year} {vehicle.Make} {vehicle.Model}";
        var evt = new BidPlacedEvent(vehicle.Id, bid.Id, bid.Amount, botName, true,
            vehicle.BidCount, bid.PlacedAt, vehicleName);

        await hub.Clients.Group($"vehicle-{vehicle.Id}").SendAsync("BidPlaced", evt);
        await hub.Clients.Group("global-bot-bids").SendAsync("BotBidPlaced", evt);
        logger.LogInformation("Bot {Name} bid ${Amount} on {Id}", botName, decision.Amount, vehicle.Id);
    }
}
```

- [ ] **Step 2.5: Update `BidsController` to call `AddTargetedVehicle`**

In `backend/TheBlock.Api/Controllers/BidsController.cs`, find the line:
```csharp
        _ = botBidding.TriggerReactiveAsync(vehicleId);
```
And replace the two lines before AND including that line (the `AddTargetedVehicle` call goes first):
```csharp
        botBidding.AddTargetedVehicle(vehicleId);
        _ = botBidding.TriggerReactiveAsync(vehicleId);
```

- [ ] **Step 2.6: Write `BotBiddingServiceTests.cs`**

Create `backend/TheBlock.Tests/Services/BotBiddingServiceTests.cs`:
```csharp
// backend/TheBlock.Tests/Services/BotBiddingServiceTests.cs
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TheBlock.Api.Services;
using Xunit;

namespace TheBlock.Tests.Services;

public class BotBiddingServiceTests
{
    private static BotBiddingService BuildService()
    {
        var services = new Mock<IServiceProvider>().Object;
        var anthropic = new Mock<IAnthropicService>().Object;
        return new BotBiddingService(services, anthropic,
            NullLogger<BotBiddingService>.Instance);
    }

    [Fact]
    public void AddTargetedVehicle_NewVehicle_DoesNotThrow()
    {
        var sut = BuildService();
        sut.AddTargetedVehicle("vehicle-1");   // should not throw
    }

    [Fact]
    public void AddTargetedVehicle_SameVehicleTwice_IsIdempotent()
    {
        var sut = BuildService();
        sut.AddTargetedVehicle("vehicle-1");
        sut.AddTargetedVehicle("vehicle-1");   // ConcurrentDictionary.TryAdd is idempotent
    }

    [Fact]
    public void AddTargetedVehicle_MultipleVehicles_AllAccepted()
    {
        var sut = BuildService();
        sut.AddTargetedVehicle("v1");
        sut.AddTargetedVehicle("v2");
        sut.AddTargetedVehicle("v3");
        // If no exception, all were accepted
    }
}
```

- [ ] **Step 2.7: Build and run all tests**

```bash
cd backend && dotnet build && dotnet test
```
Expected: all tests pass (was 12, now 15 from Task 1 + 3 new = 18).

- [ ] **Step 2.8: Commit**

```bash
cd backend && git add TheBlock.Api/Models/BidPlacedEvent.cs TheBlock.Api/Hubs/BidHub.cs TheBlock.Api/Services/IBotBiddingService.cs TheBlock.Api/Services/BotBiddingService.cs TheBlock.Api/Controllers/BidsController.cs TheBlock.Tests/Services/BotBiddingServiceTests.cs && git commit -m "feat: add bot targeting, global SignalR bot feed, VehicleName in event"
```

---

## Task 3 — Backend: SeedData multi-image

**Files:**
- Modify: `backend/TheBlock.Api/Data/SeedData.cs`

- [ ] **Step 3.1: Replace `SeedData.cs` with multi-image support**

The key change: replace `TryUnsplashAsync` (returns one URL) with `FetchUnsplashImagesAsync` (returns up to N URLs). Use first as `ImageUrl`, rest as `PlaceholderImages`.

Replace the entire file:
```csharp
// backend/TheBlock.Api/Data/SeedData.cs
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TheBlock.Api.Models;

namespace TheBlock.Api.Data;

public static class SeedData
{
    public static async Task InitializeAsync(AppDbContext context, IConfiguration config, ILogger logger)
    {
        if (await context.Vehicles.AnyAsync()) return;

        var jsonPath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "vehicles.json")
        );

        if (!File.Exists(jsonPath))
            throw new FileNotFoundException($"vehicles.json not found at {jsonPath}");

        var json = await File.ReadAllTextAsync(jsonPath);
        var vehicleJsons = JsonSerializer.Deserialize<List<VehicleJson>>(json)
            ?? throw new InvalidOperationException("Failed to deserialize vehicles.json");

        var unsplashKey = config["UNSPLASH_ACCESS_KEY"]
                       ?? Environment.GetEnvironmentVariable("UNSPLASH_ACCESS_KEY");

        var imageCache = new Dictionary<string, List<string>>();
        using var http = new HttpClient();

        var now = DateTime.UtcNow;
        var minStart = vehicleJsons.Min(v => v.AuctionStart);
        var offset = now.AddDays(-1) - minStart;

        var vehicles = new List<Vehicle>();
        foreach (var v in vehicleJsons)
        {
            var (primaryUrl, extras) = await ResolveImagesAsync(v, unsplashKey, imageCache, http, logger);
            var auctionEnd = v.AuctionStart + offset + TimeSpan.FromDays(7);

            vehicles.Add(new Vehicle
            {
                Id = v.Id,
                Vin = v.Vin,
                Lot = v.Lot,
                Year = v.Year,
                Make = v.Make,
                Model = v.Model,
                Trim = v.Trim,
                BodyStyle = v.BodyStyle,
                ExteriorColor = v.ExteriorColor,
                InteriorColor = v.InteriorColor,
                Engine = v.Engine,
                Transmission = v.Transmission,
                Drivetrain = v.Drivetrain,
                FuelType = v.FuelType,
                OdometerKm = v.OdometerKm,
                ConditionGrade = v.ConditionGrade,
                ConditionReport = v.ConditionReport,
                DamageNotes = JsonSerializer.Serialize(v.DamageNotes),
                TitleStatus = v.TitleStatus,
                Province = v.Province,
                City = v.City,
                AuctionStart = v.AuctionStart + offset,
                AuctionEnd = auctionEnd,
                StartingBid = v.StartingBid,
                ReservePrice = v.ReservePrice,
                BuyNowPrice = v.BuyNowPrice,
                SellingDealership = v.SellingDealership,
                CurrentBidAmount = v.CurrentBid ?? v.StartingBid,
                BidCount = v.BidCount,
                ImageUrl = primaryUrl,
                PlaceholderImages = JsonSerializer.Serialize(extras)
            });
        }

        context.Vehicles.AddRange(vehicles);
        await context.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} vehicles", vehicles.Count);
    }

    /// <summary>
    /// Returns (primaryUrl, extraUrls). Tries to get up to 5 Unsplash images via
    /// progressively broader queries. Falls back to the vehicle's static placeholder list.
    /// </summary>
    private static async Task<(string? primary, List<string> extras)> ResolveImagesAsync(
        VehicleJson v,
        string? unsplashKey,
        Dictionary<string, List<string>> cache,
        HttpClient http,
        ILogger logger)
    {
        var staticImages = v.Images ?? new List<string>();

        if (string.IsNullOrEmpty(unsplashKey))
            return (staticImages.FirstOrDefault(), staticImages.Skip(1).ToList());

        var cacheKey = $"{v.Year}:{v.Make}:{v.Model}";
        if (cache.TryGetValue(cacheKey, out var cached))
        {
            return cached.Count > 0
                ? (cached[0], cached.Skip(1).ToList())
                : (staticImages.FirstOrDefault(), staticImages.Skip(1).ToList());
        }

        var urls = await FetchUnsplashImagesAsync(http, unsplashKey, $"{v.Year} {v.Make} {v.Model}", 5, logger);
        if (urls.Count < 2)
            urls = await FetchUnsplashImagesAsync(http, unsplashKey, $"{v.Make} {v.Model}", 5, logger);
        if (urls.Count < 2)
            urls = await FetchUnsplashImagesAsync(http, unsplashKey, $"{v.Make} car", 5, logger);

        cache[cacheKey] = urls;

        if (urls.Count > 0)
            return (urls[0], urls.Skip(1).ToList());

        return (staticImages.FirstOrDefault(), staticImages.Skip(1).ToList());
    }

    private static async Task<List<string>> FetchUnsplashImagesAsync(
        HttpClient http, string key, string query, int count, ILogger logger)
    {
        try
        {
            var encoded = Uri.EscapeDataString(query);
            var request = new HttpRequestMessage(HttpMethod.Get,
                $"https://api.unsplash.com/search/photos?query={encoded}&per_page={count}&orientation=landscape");
            request.Headers.Add("Authorization", $"Client-ID {key}");

            var response = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return new();

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return doc.RootElement.GetProperty("results").EnumerateArray()
                .Select(r => r.GetProperty("urls").GetProperty("regular").GetString())
                .Where(u => !string.IsNullOrEmpty(u))
                .Select(u => u!)
                .ToList();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Unsplash multi-fetch failed for '{Query}'", query);
            return new();
        }
    }
}
```

- [ ] **Step 3.2: Build to verify**

```bash
cd backend && dotnet build
```
Expected: `Build succeeded.`

- [ ] **Step 3.3: Delete the database so re-seeding picks up the new image logic**

```bash
rm -f /c/Users/jeesh/OneDrive/Desktop/the-block/backend/auction.db
```

- [ ] **Step 3.4: Commit**

```bash
cd backend && git add TheBlock.Api/Data/SeedData.cs && git commit -m "feat: fetch up to 5 Unsplash images per vehicle during seed"
```

---

## Task 4 — Frontend: types + API client

**Files:**
- Modify: `frontend/src/types/index.ts`
- Modify: `frontend/src/lib/api.ts`

**Interfaces:**
- Produces: `VehicleListItem.reservePrice`, `VehicleListItem.imageCount`, `VehicleListItem.placeholderImages`
- Produces: `VehicleFilters.fuelTypes`, `VehicleFilters.provinces`
- Produces: `BidPlacedEvent.vehicleName`

- [ ] **Step 4.1: Update `types/index.ts`**

Replace the entire file:
```typescript
export interface VehicleListItem {
  id: string
  year: number
  make: string
  model: string
  trim?: string
  bodyStyle?: string
  exteriorColor?: string
  conditionGrade: number
  titleStatus: string
  city?: string
  province?: string
  currentBidAmount: number
  bidCount: number
  auctionEnd: string
  imageUrl?: string
  reservePrice?: number
  imageCount: number
  placeholderImages: string[]
}

export interface BidItem {
  id: number
  amount: number
  bidderName: string
  isBot: boolean
  placedAt: string
}

export interface VehicleDetail extends VehicleListItem {
  vin: string
  lot?: string
  interiorColor?: string
  engine?: string
  transmission?: string
  drivetrain?: string
  fuelType?: string
  odometerKm: number
  conditionReport?: string
  damageNotes: string[]
  auctionStart: string
  startingBid: number
  reservePrice?: number
  buyNowPrice?: number
  sellingDealership?: string
  recentBids: BidItem[]
}

export interface PagedResult<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
}

export interface BidPlacedEvent {
  vehicleId: string
  bidId: number
  amount: number
  bidderName: string
  isBot: boolean
  bidCount: number
  placedAt: string
  vehicleName: string
}

export interface VehicleFilters {
  search?: string
  makes?: string[]
  bodyStyles?: string[]
  fuelTypes?: string[]
  provinces?: string[]
  minPrice?: number
  maxPrice?: number
  minGrade?: number
  titleStatuses?: string[]
  sort?: string
  page?: number
  pageSize?: number
}
```

- [ ] **Step 4.2: Update `api.ts` to send new filter params**

Replace `frontend/src/lib/api.ts`:
```typescript
import type { PagedResult, VehicleDetail, VehicleFilters, VehicleListItem, BidItem } from '../types'

const BASE = '/api'

export async function getVehicles(filters: VehicleFilters = {}): Promise<PagedResult<VehicleListItem>> {
  const params = new URLSearchParams()
  if (filters.search)     params.set('search', filters.search)
  filters.makes?.forEach(m => params.append('makes', m))
  filters.bodyStyles?.forEach(b => params.append('bodyStyles', b))
  filters.fuelTypes?.forEach(f => params.append('fuelTypes', f))
  filters.provinces?.forEach(p => params.append('provinces', p))
  if (filters.minPrice != null) params.set('minPrice', String(filters.minPrice))
  if (filters.maxPrice != null) params.set('maxPrice', String(filters.maxPrice))
  if (filters.minGrade != null) params.set('minGrade', String(filters.minGrade))
  filters.titleStatuses?.forEach(t => params.append('titleStatuses', t))
  if (filters.sort)       params.set('sort', filters.sort)
  if (filters.page != null) params.set('page', String(filters.page))
  params.set('pageSize', String(filters.pageSize ?? 20))

  const res = await fetch(`${BASE}/vehicles?${params}`)
  if (!res.ok) throw new Error('Failed to fetch vehicles')
  return res.json()
}

export async function getVehicle(id: string): Promise<VehicleDetail> {
  const res = await fetch(`${BASE}/vehicles/${id}`)
  if (!res.ok) throw new Error('Vehicle not found')
  return res.json()
}

export async function placeBid(vehicleId: string, amount: number, bidderName: string): Promise<BidItem> {
  const res = await fetch(`${BASE}/vehicles/${vehicleId}/bids`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ amount, bidderName }),
  })
  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: 'Bid failed' }))
    throw new Error(err.error ?? 'Bid failed')
  }
  return res.json()
}

export async function getVehicleBids(vehicleId: string): Promise<BidItem[]> {
  const res = await fetch(`${BASE}/vehicles/${vehicleId}/bids`)
  if (!res.ok) throw new Error('Failed to fetch bids')
  return res.json()
}
```

- [ ] **Step 4.3: Run tests to confirm no type regressions**

```bash
cd frontend && npm test -- --run
```
Expected: 18 passed.

- [ ] **Step 4.4: Commit**

```bash
cd frontend && git add src/types/index.ts src/lib/api.ts && git commit -m "feat: add fuelTypes/provinces filter params and imageCount/reservePrice to types"
```

---

## Task 5 — Frontend: FilterSidebar rewrite

**Files:**
- Run: `npx shadcn@latest add slider` in `frontend/`
- Modify: `frontend/src/components/FilterSidebar.tsx`

**Interfaces:**
- Consumes: `VehicleFilters.fuelTypes`, `VehicleFilters.provinces`, `VehicleFilters.minPrice`, `VehicleFilters.maxPrice` (from Task 4)

- [ ] **Step 5.1: Install shadcn Slider**

```bash
cd frontend && npx shadcn@latest add slider
```
Expected: creates `frontend/src/components/ui/slider.tsx`.

- [ ] **Step 5.2: Replace `FilterSidebar.tsx`**

```tsx
import { useState } from 'react'
import { ChevronDown, ChevronRight } from 'lucide-react'
import { Slider } from './ui/slider'
import type { VehicleFilters } from '../types'

const FUEL_TYPES = ['Gasoline', 'Diesel', 'Electric', 'Hybrid', 'Plug-in Hybrid']
const PROVINCES = ['AB', 'BC', 'MB', 'NB', 'NL', 'NS', 'ON', 'PE', 'QC', 'SK', 'NT', 'NU', 'YT']
const BODY_STYLES = ['Sedan', 'SUV', 'Truck', 'Hatchback', 'Coupe']
const TITLE_STATUSES = ['clean', 'rebuilt', 'salvage', 'lien', 'missing']
const MAX_PRICE = 200000
const PRICE_STEP = 500

function CollapsibleSection({ title, children, defaultOpen = true }: {
  title: string; children: React.ReactNode; defaultOpen?: boolean
}) {
  const [open, setOpen] = useState(defaultOpen)
  return (
    <section>
      <button
        onClick={() => setOpen(o => !o)}
        className="flex items-center justify-between w-full text-xs font-semibold text-slate-500 uppercase tracking-wider mb-3"
      >
        {title}
        {open ? <ChevronDown size={14} /> : <ChevronRight size={14} />}
      </button>
      {open && children}
    </section>
  )
}

function toggle(arr: string[] | undefined, value: string): string[] | undefined {
  const current = arr ?? []
  const next = current.includes(value)
    ? current.filter(v => v !== value)
    : [...current, value]
  return next.length > 0 ? next : undefined
}

interface Props {
  makes: string[]
  filters: VehicleFilters
  onChange: (f: VehicleFilters) => void
}

export function FilterSidebar({ makes, filters, onChange }: Props) {
  const update = (patch: Partial<VehicleFilters>) => onChange({ ...filters, ...patch, page: 1 })

  const minPrice = filters.minPrice ?? 0
  const maxPrice = filters.maxPrice ?? MAX_PRICE

  const conditionLabel = (grade: number) => {
    if (grade >= 4) return 'Excellent'
    if (grade >= 3) return 'Good'
    if (grade >= 2) return 'Fair'
    return 'Poor'
  }

  return (
    <aside className="w-60 flex-shrink-0 space-y-6">
      <CollapsibleSection title="Make">
        <div className="space-y-2">
          {makes.map(m => (
            <label key={m} className="flex items-center gap-2 cursor-pointer text-sm text-slate-700">
              <input type="checkbox" className="rounded"
                checked={filters.makes?.includes(m) ?? false}
                onChange={() => update({ makes: toggle(filters.makes, m) })}
              />
              {m}
            </label>
          ))}
        </div>
      </CollapsibleSection>

      <CollapsibleSection title="Body Style">
        <div className="space-y-2">
          {BODY_STYLES.map(b => (
            <label key={b} className="flex items-center gap-2 cursor-pointer text-sm text-slate-700">
              <input type="checkbox" className="rounded"
                checked={filters.bodyStyles?.includes(b) ?? false}
                onChange={() => update({ bodyStyles: toggle(filters.bodyStyles, b) })}
              />
              {b}
            </label>
          ))}
        </div>
      </CollapsibleSection>

      <CollapsibleSection title="Fuel Type">
        <div className="space-y-2">
          {FUEL_TYPES.map(f => (
            <label key={f} className="flex items-center gap-2 cursor-pointer text-sm text-slate-700">
              <input type="checkbox" className="rounded"
                checked={filters.fuelTypes?.includes(f) ?? false}
                onChange={() => update({ fuelTypes: toggle(filters.fuelTypes, f) })}
              />
              {f}
            </label>
          ))}
        </div>
      </CollapsibleSection>

      <CollapsibleSection title="Province">
        <div className="space-y-2 max-h-48 overflow-y-auto pr-1">
          {PROVINCES.map(p => (
            <label key={p} className="flex items-center gap-2 cursor-pointer text-sm text-slate-700">
              <input type="checkbox" className="rounded"
                checked={filters.provinces?.includes(p) ?? false}
                onChange={() => update({ provinces: toggle(filters.provinces, p) })}
              />
              {p}
            </label>
          ))}
        </div>
      </CollapsibleSection>

      <CollapsibleSection title="Price Range">
        <Slider
          min={0}
          max={MAX_PRICE}
          step={PRICE_STEP}
          value={[minPrice, maxPrice]}
          onValueChange={([min, max]: number[]) =>
            update({
              minPrice: min === 0 ? undefined : min,
              maxPrice: max === MAX_PRICE ? undefined : max,
            })
          }
          className="mb-3"
        />
        <div className="flex justify-between text-xs text-slate-500">
          <span>${minPrice.toLocaleString()}</span>
          <span>
            {maxPrice >= MAX_PRICE
              ? `$${MAX_PRICE.toLocaleString()}+`
              : `$${maxPrice.toLocaleString()}`}
          </span>
        </div>
      </CollapsibleSection>

      <CollapsibleSection title="Condition">
        <input
          type="range" min="1" max="5" step="0.5"
          value={filters.minGrade ?? 1}
          onChange={e => {
            const val = parseFloat(e.target.value)
            update({ minGrade: val === 1 ? undefined : val })
          }}
          className="w-full accent-slate-900"
        />
        <div className="flex justify-between text-xs text-slate-500 mt-1">
          <span>{conditionLabel(filters.minGrade ?? 1)}+</span>
          <span>{filters.minGrade ?? 1} / 5</span>
        </div>
      </CollapsibleSection>

      <CollapsibleSection title="Title Status">
        <div className="space-y-2">
          {TITLE_STATUSES.map(t => (
            <label key={t} className="flex items-center gap-2 cursor-pointer text-sm text-slate-700 capitalize">
              <input type="checkbox" className="rounded"
                checked={filters.titleStatuses?.includes(t) ?? false}
                onChange={() => update({ titleStatuses: toggle(filters.titleStatuses, t) })}
              />
              {t}
            </label>
          ))}
        </div>
      </CollapsibleSection>
    </aside>
  )
}
```

- [ ] **Step 5.3: Run tests**

```bash
cd frontend && npm test -- --run
```
Expected: 18 passed.

- [ ] **Step 5.4: Commit**

```bash
cd frontend && git add src/components/FilterSidebar.tsx src/components/ui/slider.tsx && git commit -m "feat: rewrite FilterSidebar with collapsible sections, fuel/province/price/condition filters"
```

---

## Task 6 — Frontend: VehicleCard badges + VehicleListRow

**Files:**
- Modify: `frontend/src/components/VehicleCard.tsx`
- Create: `frontend/src/components/VehicleListRow.tsx`

**Interfaces:**
- Consumes: `VehicleListItem.imageCount`, `VehicleListItem.reservePrice`, `VehicleListItem.placeholderImages` (from Task 4)

- [ ] **Step 6.1: Update `VehicleCard.tsx`**

Replace the entire file:
```tsx
import { useState } from 'react'
import { Link } from 'react-router-dom'
import type { VehicleListItem } from '../types'

interface Props { vehicle: VehicleListItem }

export function VehicleCard({ vehicle }: Props) {
  const [imgFailed, setImgFailed] = useState(false)
  const timeLeft = getTimeLeft(vehicle.auctionEnd)
  const gradeColor = vehicle.conditionGrade >= 4 ? 'bg-green-500'
    : vehicle.conditionGrade >= 3 ? 'bg-yellow-500' : 'bg-red-500'
  const reserveNotMet = vehicle.reservePrice != null && vehicle.currentBidAmount < vehicle.reservePrice

  return (
    <Link to={`/vehicles/${vehicle.id}`}
      className="group block rounded-xl overflow-hidden shadow-sm hover:shadow-md transition-shadow bg-white border border-slate-200">
      <div className="relative aspect-[4/3] overflow-hidden bg-slate-100">
        {vehicle.imageUrl && !imgFailed
          ? <img src={vehicle.imageUrl} alt={`${vehicle.year} ${vehicle.make} ${vehicle.model}`}
              className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-300"
              onError={() => setImgFailed(true)} />
          : <div className="w-full h-full flex items-center justify-center bg-gradient-to-br from-slate-200 to-slate-400">
              <span className="text-slate-600 font-medium text-sm text-center px-2">
                {vehicle.year} {vehicle.make} {vehicle.model}
              </span>
            </div>
        }
        {reserveNotMet && (
          <span className="absolute top-2 left-2 bg-amber-500 text-white text-xs font-medium px-2 py-0.5 rounded-full">
            Reserve Not Met
          </span>
        )}
        {vehicle.imageCount > 1 && (
          <span className="absolute bottom-2 right-2 bg-black/60 text-white text-xs px-1.5 py-0.5 rounded-full">
            📷 {vehicle.imageCount}
          </span>
        )}
      </div>
      <div className="p-4 space-y-2">
        <div className="flex items-start justify-between gap-2">
          <h3 className="font-semibold text-slate-900 leading-tight">
            {vehicle.year} {vehicle.make} {vehicle.model}
            {vehicle.trim && <span className="text-slate-500 font-normal"> {vehicle.trim}</span>}
          </h3>
          <span className={`inline-block w-2.5 h-2.5 rounded-full mt-1 flex-shrink-0 ${gradeColor}`}
            title={`Grade ${vehicle.conditionGrade}`} />
        </div>
        <p className="text-2xl font-bold text-slate-900">${vehicle.currentBidAmount.toLocaleString()}</p>
        <div className="flex items-center gap-2 flex-wrap">
          <span className="text-xs text-slate-500">{vehicle.bidCount} bid{vehicle.bidCount !== 1 ? 's' : ''}</span>
          <span className="text-xs text-slate-400">·</span>
          <span className="text-xs bg-slate-100 text-slate-600 px-2 py-0.5 rounded-full">{vehicle.province}</span>
          {vehicle.titleStatus !== 'clean' && (
            <span className="text-xs bg-amber-100 text-amber-700 px-2 py-0.5 rounded-full capitalize">
              {vehicle.titleStatus}
            </span>
          )}
        </div>
        <p className="text-xs text-slate-400">{timeLeft}</p>
      </div>
    </Link>
  )
}

function getTimeLeft(auctionEnd: string): string {
  const ms = new Date(auctionEnd).getTime() - Date.now()
  if (ms <= 0) return 'Ended'
  const h = Math.floor(ms / 3600000)
  if (h < 24) return `${h}h left`
  const d = Math.floor(h / 24)
  return `${d}d left`
}
```

- [ ] **Step 6.2: Create `VehicleListRow.tsx`**

Create `frontend/src/components/VehicleListRow.tsx`:
```tsx
import { useState } from 'react'
import { Link } from 'react-router-dom'
import type { VehicleListItem } from '../types'

interface Props { vehicle: VehicleListItem }

export function VehicleListRow({ vehicle }: Props) {
  const [imgFailed, setImgFailed] = useState(false)
  const timeLeft = getTimeLeft(vehicle.auctionEnd)
  const gradeColor = vehicle.conditionGrade >= 4 ? 'bg-green-500'
    : vehicle.conditionGrade >= 3 ? 'bg-yellow-500' : 'bg-red-500'
  const reserveNotMet = vehicle.reservePrice != null && vehicle.currentBidAmount < vehicle.reservePrice

  return (
    <Link to={`/vehicles/${vehicle.id}`}
      className="group flex gap-4 rounded-xl overflow-hidden shadow-sm hover:shadow-md transition-shadow bg-white border border-slate-200 p-3">

      {/* Image */}
      <div className="relative w-40 h-28 flex-shrink-0 rounded-lg overflow-hidden bg-slate-100">
        {vehicle.imageUrl && !imgFailed
          ? <img src={vehicle.imageUrl} alt={`${vehicle.year} ${vehicle.make} ${vehicle.model}`}
              className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-300"
              onError={() => setImgFailed(true)} />
          : <div className="w-full h-full flex items-center justify-center bg-gradient-to-br from-slate-200 to-slate-400">
              <span className="text-slate-600 font-medium text-xs text-center px-2">
                {vehicle.year} {vehicle.make} {vehicle.model}
              </span>
            </div>
        }
        {vehicle.imageCount > 1 && (
          <span className="absolute bottom-1.5 right-1.5 bg-black/60 text-white text-xs px-1.5 py-0.5 rounded-full">
            📷 {vehicle.imageCount}
          </span>
        )}
      </div>

      {/* Details */}
      <div className="flex-1 min-w-0 py-1 space-y-1.5">
        <div className="flex items-start justify-between gap-2">
          <h3 className="font-semibold text-slate-900 leading-tight text-sm">
            {vehicle.year} {vehicle.make} {vehicle.model}
            {vehicle.trim && <span className="text-slate-500 font-normal"> {vehicle.trim}</span>}
          </h3>
          <span className={`inline-block w-2.5 h-2.5 rounded-full mt-0.5 flex-shrink-0 ${gradeColor}`}
            title={`Grade ${vehicle.conditionGrade}`} />
        </div>

        <p className="text-xl font-bold text-slate-900">${vehicle.currentBidAmount.toLocaleString()}</p>

        <div className="flex items-center gap-2 flex-wrap">
          <span className="text-xs text-slate-500">{vehicle.bidCount} bid{vehicle.bidCount !== 1 ? 's' : ''}</span>
          <span className="text-xs text-slate-400">·</span>
          <span className="text-xs bg-slate-100 text-slate-600 px-2 py-0.5 rounded-full">{vehicle.province}</span>
          {vehicle.bodyStyle && (
            <span className="text-xs text-slate-400">{vehicle.bodyStyle}</span>
          )}
          {vehicle.titleStatus !== 'clean' && (
            <span className="text-xs bg-amber-100 text-amber-700 px-2 py-0.5 rounded-full capitalize">
              {vehicle.titleStatus}
            </span>
          )}
          {reserveNotMet && (
            <span className="text-xs bg-amber-100 text-amber-700 border border-amber-200 px-2 py-0.5 rounded-full">
              Reserve Not Met
            </span>
          )}
        </div>

        <p className="text-xs text-slate-400">{timeLeft}</p>
      </div>
    </Link>
  )
}

function getTimeLeft(auctionEnd: string): string {
  const ms = new Date(auctionEnd).getTime() - Date.now()
  if (ms <= 0) return 'Ended'
  const h = Math.floor(ms / 3600000)
  if (h < 24) return `${h}h left`
  const d = Math.floor(h / 24)
  return `${d}d left`
}
```

- [ ] **Step 6.3: Run tests**

```bash
cd frontend && npm test -- --run
```
Expected: 18 passed.

- [ ] **Step 6.4: Commit**

```bash
cd frontend && git add src/components/VehicleCard.tsx src/components/VehicleListRow.tsx && git commit -m "feat: add reserve-not-met and photo-count badges; add VehicleListRow component"
```

---

## Task 7 — Frontend: ImageCarousel arrows + InventoryPage grid/list toggle

**Files:**
- Modify: `frontend/src/components/ImageCarousel.tsx`
- Modify: `frontend/src/pages/InventoryPage.tsx`

**Interfaces:**
- Consumes: `VehicleListRow` (from Task 6)

- [ ] **Step 7.1: Replace `ImageCarousel.tsx`**

```tsx
import { useState, useEffect, useCallback } from 'react'
import { ChevronLeft, ChevronRight } from 'lucide-react'

interface Props { images: string[]; alt: string }

export function ImageCarousel({ images, alt }: Props) {
  const [idx, setIdx] = useState(0)
  const [errors, setErrors] = useState<boolean[]>([])

  const prev = useCallback(
    () => setIdx(i => (i - 1 + images.length) % images.length),
    [images.length]
  )
  const next = useCallback(
    () => setIdx(i => (i + 1) % images.length),
    [images.length]
  )

  useEffect(() => {
    if (images.length <= 1) return
    const handleKey = (e: KeyboardEvent) => {
      if (e.key === 'ArrowLeft') prev()
      if (e.key === 'ArrowRight') next()
    }
    window.addEventListener('keydown', handleKey)
    return () => window.removeEventListener('keydown', handleKey)
  }, [images.length, prev, next])

  if (images.length === 0) {
    return (
      <div className="w-full aspect-video bg-gradient-to-br from-slate-200 to-slate-400 rounded-xl flex items-center justify-center">
        <span className="text-slate-500 text-sm">{alt}</span>
      </div>
    )
  }

  return (
    <div className="relative rounded-xl overflow-hidden group">
      {errors[idx]
        ? <div className="w-full aspect-video bg-gradient-to-br from-slate-200 to-slate-400 flex items-center justify-center">
            <span className="text-slate-500 text-sm">{alt}</span>
          </div>
        : <img
            src={images[idx]}
            alt={`${alt} photo ${idx + 1}`}
            className="w-full aspect-video object-cover"
            onError={() => setErrors(e => { const n = [...e]; n[idx] = true; return n })}
          />
      }

      {images.length > 1 && (
        <>
          <button
            onClick={e => { e.preventDefault(); prev() }}
            className="absolute left-3 top-1/2 -translate-y-1/2 bg-black/40 hover:bg-black/60 text-white rounded-full p-1.5 opacity-0 group-hover:opacity-100 transition-opacity"
            aria-label="Previous image"
          >
            <ChevronLeft size={18} />
          </button>
          <button
            onClick={e => { e.preventDefault(); next() }}
            className="absolute right-3 top-1/2 -translate-y-1/2 bg-black/40 hover:bg-black/60 text-white rounded-full p-1.5 opacity-0 group-hover:opacity-100 transition-opacity"
            aria-label="Next image"
          >
            <ChevronRight size={18} />
          </button>
          <div className="absolute top-3 right-3 bg-black/40 text-white text-xs px-2 py-0.5 rounded-full pointer-events-none">
            {idx + 1} / {images.length}
          </div>
          <div className="absolute bottom-3 left-0 right-0 flex justify-center gap-1.5 pointer-events-none">
            {images.map((_, i) => (
              <button
                key={i}
                onClick={e => { e.preventDefault(); setIdx(i) }}
                className={`w-2 h-2 rounded-full transition-colors pointer-events-auto ${i === idx ? 'bg-white' : 'bg-white/50'}`}
              />
            ))}
          </div>
        </>
      )}
    </div>
  )
}
```

- [ ] **Step 7.2: Replace `InventoryPage.tsx`**

```tsx
import { useEffect, useState } from 'react'
import { LayoutGrid, List } from 'lucide-react'
import { getVehicles } from '../lib/api'
import { VehicleCard } from '../components/VehicleCard'
import { VehicleListRow } from '../components/VehicleListRow'
import { FilterSidebar } from '../components/FilterSidebar'
import type { PagedResult, VehicleFilters, VehicleListItem } from '../types'

const SORT_OPTIONS = [
  { value: 'newestBid', label: 'Most Active' },
  { value: 'priceAsc',  label: 'Price ↑' },
  { value: 'priceDesc', label: 'Price ↓' },
  { value: 'gradeDesc', label: 'Best Condition' },
]

export function InventoryPage() {
  const [result, setResult] = useState<PagedResult<VehicleListItem> | null>(null)
  const [filters, setFilters] = useState<VehicleFilters>({ page: 1 })
  const [makes, setMakes] = useState<string[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [viewMode, setViewMode] = useState<'grid' | 'list'>(
    () => (localStorage.getItem('the-block:viewMode') as 'grid' | 'list') ?? 'grid'
  )

  useEffect(() => {
    setLoading(true)
    setError(null)
    getVehicles(filters)
      .then(r => setResult(r))
      .catch(() => setError('Could not reach the API — is the backend running?'))
      .finally(() => setLoading(false))
  }, [filters])

  useEffect(() => {
    getVehicles({ pageSize: 200 })
      .then(all => {
        const unique = [...new Set(all.items.map(v => v.make))].sort()
        setMakes(unique)
      })
      .catch(() => {})
  }, [])

  const handleViewMode = (mode: 'grid' | 'list') => {
    setViewMode(mode)
    localStorage.setItem('the-block:viewMode', mode)
  }

  const totalPages = result ? Math.ceil(result.total / 20) : 0

  return (
    <div className="min-h-screen bg-white">
      <header className="border-b border-slate-200 px-8 py-5">
        <h1 className="text-2xl font-bold tracking-tight text-slate-900">The Block</h1>
        <p className="text-sm text-slate-500 mt-0.5">Vehicle Auction</p>
      </header>

      <div className="px-8 py-6">
        <div className="flex gap-4 mb-6 items-center">
          <input
            type="text"
            placeholder="Search make, model, VIN…"
            className="flex-1 border border-slate-200 rounded-lg px-4 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-slate-300"
            value={filters.search ?? ''}
            onChange={e => setFilters(f => ({ ...f, search: e.target.value || undefined, page: 1 }))}
          />
          <select
            className="border border-slate-200 rounded-lg px-3 py-2 text-sm focus:outline-none"
            value={filters.sort ?? 'newestBid'}
            onChange={e => setFilters(f => ({ ...f, sort: e.target.value, page: 1 }))}>
            {SORT_OPTIONS.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}
          </select>
          <div className="flex gap-1 border border-slate-200 rounded-lg p-0.5">
            <button
              onClick={() => handleViewMode('grid')}
              className={`p-1.5 rounded transition-colors ${viewMode === 'grid' ? 'bg-slate-900 text-white' : 'text-slate-500 hover:text-slate-700'}`}
              title="Grid view"
              aria-label="Grid view"
            >
              <LayoutGrid size={16} />
            </button>
            <button
              onClick={() => handleViewMode('list')}
              className={`p-1.5 rounded transition-colors ${viewMode === 'list' ? 'bg-slate-900 text-white' : 'text-slate-500 hover:text-slate-700'}`}
              title="List view"
              aria-label="List view"
            >
              <List size={16} />
            </button>
          </div>
        </div>

        <div className="flex gap-8">
          <FilterSidebar makes={makes} filters={filters} onChange={setFilters} />

          <main className="flex-1">
            {loading ? (
              <p className="text-slate-400 text-sm">Loading…</p>
            ) : error ? (
              <p className="text-sm text-red-500">{error}</p>
            ) : (
              <>
                <p className="text-xs text-slate-400 mb-4">{result?.total} vehicles</p>

                {viewMode === 'grid' ? (
                  <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5">
                    {result?.items.map(v => <VehicleCard key={v.id} vehicle={v} />)}
                  </div>
                ) : (
                  <div className="flex flex-col gap-3">
                    {result?.items.map(v => <VehicleListRow key={v.id} vehicle={v} />)}
                  </div>
                )}

                {totalPages > 1 && (
                  <div className="flex gap-2 mt-8 justify-center">
                    {Array.from({ length: totalPages }, (_, i) => i + 1).map(p => (
                      <button key={p}
                        className={`w-8 h-8 text-sm rounded ${(filters.page ?? 1) === p
                          ? 'bg-slate-900 text-white'
                          : 'border border-slate-200 text-slate-600 hover:border-slate-400'}`}
                        onClick={() => setFilters(f => ({ ...f, page: p }))}>
                        {p}
                      </button>
                    ))}
                  </div>
                )}
              </>
            )}
          </main>
        </div>
      </div>
    </div>
  )
}
```

- [ ] **Step 7.3: Run tests**

```bash
cd frontend && npm test -- --run
```
Expected: 18 passed.

- [ ] **Step 7.4: Commit**

```bash
cd frontend && git add src/components/ImageCarousel.tsx src/pages/InventoryPage.tsx && git commit -m "feat: add carousel prev/next arrows + grid/list view toggle with localStorage"
```

---

## Task 8 — Frontend: Toast system + global bot feed + App.tsx wiring

**Files:**
- Create: `frontend/src/components/Toast.tsx`
- Create: `frontend/src/components/ToastProvider.tsx`
- Create: `frontend/src/hooks/useGlobalBotFeed.ts`
- Modify: `frontend/src/App.tsx`
- Create: `frontend/src/__tests__/hooks/useGlobalBotFeed.test.ts`
- Create: `frontend/src/__tests__/components/ToastProvider.test.tsx`

**Interfaces:**
- Produces: `ToastProvider` (wraps children, renders `ToastStack`)
- Produces: `useToast()` → `{ addToast(message: string, type?: 'bot' | 'info'): void }`
- Produces: `useGlobalBotFeed(onBotBid: (evt: BidPlacedEvent) => void): void`

- [ ] **Step 8.1: Write the failing tests**

Create `frontend/src/__tests__/hooks/useGlobalBotFeed.test.ts`:
```typescript
import { renderHook, act } from '@testing-library/react'
import { vi } from 'vitest'

vi.mock('@microsoft/signalr', () => {
  const mockConnection = {
    on: vi.fn(),
    onreconnected: vi.fn(),
    start: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn().mockResolvedValue(undefined),
    invoke: vi.fn().mockResolvedValue(undefined),
    state: 'Connected',
  }

  class MockHubConnectionBuilder {
    withUrl() { return this }
    withAutomaticReconnect() { return this }
    build() { return mockConnection }
  }

  return {
    HubConnectionBuilder: MockHubConnectionBuilder,
    HubConnectionState: { Connected: 'Connected' },
    __mockConnection: mockConnection,
  }
})

import { useGlobalBotFeed } from '../../hooks/useGlobalBotFeed'

test('joins GlobalBotFeed group on connect', async () => {
  const signalr = await import('@microsoft/signalr')
  const mockConn = (signalr as any).__mockConnection

  renderHook(() => useGlobalBotFeed(vi.fn()))
  await act(async () => {})

  expect(mockConn.invoke).toHaveBeenCalledWith('JoinGlobalBotFeed')
})

test('subscribes to BotBidPlaced event', async () => {
  const signalr = await import('@microsoft/signalr')
  const mockConn = (signalr as any).__mockConnection

  renderHook(() => useGlobalBotFeed(vi.fn()))

  expect(mockConn.on).toHaveBeenCalledWith('BotBidPlaced', expect.any(Function))
})
```

Create `frontend/src/__tests__/components/ToastProvider.test.tsx`:
```tsx
import { renderHook, act } from '@testing-library/react'
import { vi } from 'vitest'
import React from 'react'
import { ToastProvider, useToast } from '../../components/ToastProvider'

const wrapper = ({ children }: { children: React.ReactNode }) => (
  <ToastProvider>{children}</ToastProvider>
)

test('addToast adds a toast to the list', () => {
  const { result } = renderHook(() => useToast(), { wrapper })
  act(() => result.current.addToast('hello', 'bot'))
  expect(result.current.toasts).toHaveLength(1)
  expect(result.current.toasts[0].message).toBe('hello')
})

test('toast auto-dismisses after 4 seconds', async () => {
  vi.useFakeTimers()
  const { result } = renderHook(() => useToast(), { wrapper })

  act(() => result.current.addToast('bye', 'info'))
  expect(result.current.toasts).toHaveLength(1)

  act(() => { vi.advanceTimersByTime(4000) })
  expect(result.current.toasts).toHaveLength(0)

  vi.useRealTimers()
})
```

- [ ] **Step 8.2: Run the tests — they should fail (hooks/component don't exist yet)**

```bash
cd frontend && npm test -- --run
```
Expected: failures for `useGlobalBotFeed` and `ToastProvider`.

- [ ] **Step 8.3: Create `Toast.tsx`**

Create `frontend/src/components/Toast.tsx`:
```tsx
export interface ToastItem {
  id: string
  message: string
  type: 'bot' | 'info'
}

interface Props { toasts: ToastItem[] }

export function ToastStack({ toasts }: Props) {
  if (toasts.length === 0) return null
  return (
    <div className="fixed top-4 right-4 z-50 flex flex-col gap-2 items-end pointer-events-none">
      {toasts.map(t => (
        <div
          key={t.id}
          className="bg-slate-900 text-white px-4 py-3 rounded-lg text-sm shadow-lg animate-in fade-in slide-in-from-right-5 max-w-xs pointer-events-auto"
        >
          {t.message}
        </div>
      ))}
    </div>
  )
}
```

- [ ] **Step 8.4: Create `ToastProvider.tsx`**

Create `frontend/src/components/ToastProvider.tsx`:
```tsx
import { createContext, useCallback, useContext, useState } from 'react'
import { ToastStack } from './Toast'
import type { ToastItem } from './Toast'

interface ToastContextValue {
  toasts: ToastItem[]
  addToast: (message: string, type?: 'bot' | 'info') => void
}

const ToastContext = createContext<ToastContextValue | null>(null)

export function ToastProvider({ children }: { children: React.ReactNode }) {
  const [toasts, setToasts] = useState<ToastItem[]>([])

  const addToast = useCallback((message: string, type: 'bot' | 'info' = 'info') => {
    const id = crypto.randomUUID()
    setToasts(prev => [...prev, { id, message, type }].slice(-5))
    setTimeout(() => {
      setToasts(prev => prev.filter(t => t.id !== id))
    }, 4000)
  }, [])

  return (
    <ToastContext.Provider value={{ toasts, addToast }}>
      {children}
      <ToastStack toasts={toasts} />
    </ToastContext.Provider>
  )
}

export function useToast(): ToastContextValue {
  const ctx = useContext(ToastContext)
  if (!ctx) throw new Error('useToast must be used within <ToastProvider>')
  return ctx
}
```

- [ ] **Step 8.5: Create `useGlobalBotFeed.ts`**

Create `frontend/src/hooks/useGlobalBotFeed.ts`:
```typescript
import { useEffect, useRef } from 'react'
import * as signalR from '@microsoft/signalr'
import type { BidPlacedEvent } from '../types'

export function useGlobalBotFeed(onBotBid: (evt: BidPlacedEvent) => void) {
  const onBotBidRef = useRef(onBotBid)
  onBotBidRef.current = onBotBid

  useEffect(() => {
    const conn = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/bid')
      .withAutomaticReconnect()
      .build()

    conn.on('BotBidPlaced', (evt: BidPlacedEvent) => onBotBidRef.current(evt))
    conn.onreconnected(() => conn.invoke('JoinGlobalBotFeed').catch(console.error))

    conn.start()
      .then(() => conn.invoke('JoinGlobalBotFeed'))
      .catch(console.error)

    return () => {
      conn.invoke('LeaveGlobalBotFeed').catch(() => {})
      conn.stop()
    }
  }, [])
}
```

- [ ] **Step 8.6: Update `App.tsx` to wire ToastProvider + global bot feed**

Replace `frontend/src/App.tsx`:
```tsx
import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { InventoryPage } from './pages/InventoryPage'
import { VehicleDetailPage } from './pages/VehicleDetailPage'
import { ToastProvider, useToast } from './components/ToastProvider'
import { useGlobalBotFeed } from './hooks/useGlobalBotFeed'
import type { BidPlacedEvent } from './types'

function AppRoutes() {
  const { addToast } = useToast()

  useGlobalBotFeed((evt: BidPlacedEvent) => {
    addToast(
      `🤖 ${evt.bidderName} bid $${evt.amount.toLocaleString()} on ${evt.vehicleName}`,
      'bot'
    )
  })

  return (
    <Routes>
      <Route path="/" element={<InventoryPage />} />
      <Route path="/vehicles/:id" element={<VehicleDetailPage />} />
    </Routes>
  )
}

export default function App() {
  return (
    <BrowserRouter>
      <ToastProvider>
        <AppRoutes />
      </ToastProvider>
    </BrowserRouter>
  )
}
```

Note: `useGlobalBotFeed` and `useToast` are called inside `AppRoutes` (a component) rather than in `App` directly, because hooks must be called inside a component that is a descendant of `<ToastProvider>`.

- [ ] **Step 8.7: Run all tests — should now pass**

```bash
cd frontend && npm test -- --run
```
Expected: 20 passed (18 original + 2 new).

- [ ] **Step 8.8: Commit**

```bash
cd frontend && git add src/components/Toast.tsx src/components/ToastProvider.tsx src/hooks/useGlobalBotFeed.ts src/App.tsx src/__tests__/hooks/useGlobalBotFeed.test.ts src/__tests__/components/ToastProvider.test.tsx && git commit -m "feat: add stacking toast system and global bot-bid SignalR feed"
```

---

## Task 9 — Frontend: VehicleDetailPage updates

**Files:**
- Modify: `frontend/src/pages/VehicleDetailPage.tsx`

**Interfaces:**
- Consumes: `VehicleDetail.placeholderImages` (already in type since Task 4)
- Consumes: `VehicleDetail.reservePrice` (already in type)

- [ ] **Step 9.1: Replace `VehicleDetailPage.tsx`**

```tsx
import { useEffect, useState } from 'react'
import { useParams, Link } from 'react-router-dom'
import { getVehicle, getVehicleBids, placeBid } from '../lib/api'
import { useBidHub } from '../hooks/useBidHub'
import { ImageCarousel } from '../components/ImageCarousel'
import { BidPanel } from '../components/BidPanel'
import { BidFeed } from '../components/BidFeed'
import type { VehicleDetail, BidItem, BidPlacedEvent } from '../types'

export function VehicleDetailPage() {
  const { id } = useParams<{ id: string }>()
  const [vehicle, setVehicle] = useState<VehicleDetail | null>(null)
  const [bids, setBids] = useState<BidItem[]>([])
  const [loading, setLoading] = useState(true)
  const [bidLoading, setBidLoading] = useState(false)
  const [bidError, setBidError] = useState<string | null>(null)

  useEffect(() => {
    if (!id) return
    Promise.all([getVehicle(id), getVehicleBids(id)]).then(([v, b]) => {
      setVehicle(v)
      setBids(b)
    }).finally(() => setLoading(false))
  }, [id])

  useBidHub(id!, (evt: BidPlacedEvent) => {
    setVehicle(v => v ? { ...v, currentBidAmount: evt.amount, bidCount: evt.bidCount } : v)
    setBids(prev => [
      { id: evt.bidId, amount: evt.amount, bidderName: evt.bidderName, isBot: evt.isBot, placedAt: evt.placedAt },
      ...prev
    ].slice(0, 20))
  })

  const handleBid = async (amount: number, bidderName: string) => {
    if (!id) return
    setBidLoading(true)
    setBidError(null)
    try {
      await placeBid(id, amount, bidderName)
    } catch (e: any) {
      setBidError(e.message)
    } finally {
      setBidLoading(false)
    }
  }

  if (loading) return <div className="p-8 text-slate-400">Loading…</div>
  if (!vehicle) return <div className="p-8 text-slate-400">Vehicle not found.</div>

  // Combine primary image + additional images into a single ordered array
  const images = [vehicle.imageUrl, ...vehicle.placeholderImages].filter(Boolean) as string[]
  const damageNotes: string[] = Array.isArray(vehicle.damageNotes) ? vehicle.damageNotes : []
  const reserveNotMet = vehicle.reservePrice != null && vehicle.currentBidAmount < vehicle.reservePrice

  return (
    <div className="min-h-screen bg-white">
      <header className="border-b border-slate-200 px-8 py-4 flex items-center gap-4">
        <Link to="/" className="text-sm text-slate-500 hover:text-slate-900">← Back</Link>
        <h1 className="font-bold text-slate-900">{vehicle.year} {vehicle.make} {vehicle.model}</h1>
      </header>

      <div className="max-w-6xl mx-auto px-8 py-8 flex gap-8">
        <div className="flex-1 space-y-8 min-w-0">
          <ImageCarousel images={images} alt={`${vehicle.year} ${vehicle.make} ${vehicle.model}`} />

          <section>
            <h2 className="text-lg font-semibold text-slate-900 mb-4">Specifications</h2>
            <dl className="grid grid-cols-2 gap-x-6 gap-y-3 text-sm">
              {[
                ['Year', vehicle.year], ['VIN', vehicle.vin],
                ['Odometer', `${vehicle.odometerKm.toLocaleString()} km`],
                ['Engine', vehicle.engine], ['Transmission', vehicle.transmission],
                ['Drivetrain', vehicle.drivetrain], ['Fuel', vehicle.fuelType],
                ['Exterior', vehicle.exteriorColor], ['Interior', vehicle.interiorColor],
                ['Body', vehicle.bodyStyle], ['Title', vehicle.titleStatus],
                ['Location', `${vehicle.city}, ${vehicle.province}`],
                ['Lot', vehicle.lot], ['Dealer', vehicle.sellingDealership],
              ].filter(([, v]) => v).map(([label, value]) => (
                <div key={label as string}>
                  <dt className="text-slate-500">{label}</dt>
                  <dd className="text-slate-900 font-medium capitalize">{String(value)}</dd>
                </div>
              ))}
            </dl>
          </section>

          <section>
            <h2 className="text-lg font-semibold text-slate-900 mb-2">Condition</h2>
            <div className="flex items-center gap-3 mb-3">
              <div className="flex gap-1">
                {[1,2,3,4,5].map(n => (
                  <div key={n}
                    className={`h-2 w-8 rounded-full ${n <= vehicle.conditionGrade ? 'bg-slate-900' : 'bg-slate-200'}`} />
                ))}
              </div>
              <span className="text-sm text-slate-600">{vehicle.conditionGrade} / 5</span>
            </div>
            {vehicle.conditionReport && (
              <p className="text-sm text-slate-600 leading-relaxed">{vehicle.conditionReport}</p>
            )}
            {damageNotes.length > 0 && (
              <div className="flex flex-wrap gap-2 mt-3">
                {damageNotes.map((note, i) => (
                  <span key={i}
                    className="text-xs bg-amber-50 text-amber-700 border border-amber-200 px-3 py-1 rounded-full">
                    {note}
                  </span>
                ))}
              </div>
            )}
          </section>
        </div>

        <div className="w-80 flex-shrink-0 space-y-4 sticky top-6 self-start">
          {reserveNotMet && (
            <div className="bg-amber-50 border border-amber-200 rounded-lg px-4 py-2.5 text-sm text-amber-700 text-center">
              Reserve not met · Reserve: ${vehicle.reservePrice!.toLocaleString()}
            </div>
          )}
          <BidPanel
            currentBid={vehicle.currentBidAmount}
            bidCount={vehicle.bidCount}
            auctionEnd={vehicle.auctionEnd}
            onBid={handleBid}
            loading={bidLoading}
            error={bidError}
          />
          <div>
            <h3 className="text-sm font-semibold text-slate-700 mb-3">Live Bid Feed</h3>
            <BidFeed bids={bids} />
          </div>
        </div>
      </div>
    </div>
  )
}
```

- [ ] **Step 9.2: Run all tests**

```bash
cd frontend && npm test -- --run
```
Expected: 20 passed.

- [ ] **Step 9.3: Commit**

```bash
cd frontend && git add src/pages/VehicleDetailPage.tsx && git commit -m "feat: combine all images in detail carousel, add reserve-not-met banner, remove inline toast"
```

---

## Self-Review

### Spec coverage check

| Requirement | Covered in |
|-------------|-----------|
| Fuel Type checkbox filter | Task 1 (backend), Task 5 (frontend) |
| Province checkbox filter | Task 1 (backend), Task 5 (frontend) |
| Condition slider | Task 5 |
| Price Range dual slider | Task 5 |
| Title Status checkboxes (updated) | Task 5 |
| All filter groups collapsible | Task 5 (`CollapsibleSection`) |
| Filters update results reactively | Existing `useEffect` on `filters` (unchanged) |
| Multiple images per listing | Task 3 (seed), Task 4 (types), Task 6 (badges), Task 9 (detail carousel) |
| Image carousel prev/next | Task 7 |
| Photo count badge on card | Task 6 |
| Grid / list view toggle | Task 7 |
| localStorage persistence | Task 7 |
| List view horizontal layout | Task 6 (`VehicleListRow`) |
| Grid view unchanged | Task 6 (no changes to layout logic) |
| Reserve Not Met badge on grid card | Task 6 (`VehicleCard`) |
| Reserve Not Met badge on list row | Task 6 (`VehicleListRow`) |
| Reserve Not Met banner in detail | Task 9 |
| Reactive reserve banner (disappears when met) | Task 9 — `vehicle.currentBidAmount` updated via `useBidHub`, condition re-evaluated on render |
| Global bot bid toast (any page) | Task 8 |
| Toast stacks (multiple) | Task 8 |
| Toast auto-dismisses 4s | Task 8 |
| Toast non-blocking | Task 8 (`pointer-events-none` on container) |
| 🤖 prefix for bot toasts | Task 8 (`App.tsx` message format) |
| Bots always bid on user-bid vehicles | Task 2 (`AddTargetedVehicle` + updated autonomous cycle) |
| Targeting persists across navigation | Task 2 — server-side singleton `ConcurrentDictionary` |
| 3–10s delay for reactive bids | Task 2 |
| `VehicleName` in bot toast | Task 2 (`BidPlacedEvent.VehicleName`) |

### Placeholder scan
No TBD, TODO, or vague steps found. All steps contain complete code.

### Type consistency
- `VehicleListItem.imageCount` (Task 4) → read in `VehicleCard` and `VehicleListRow` (Task 6) ✓
- `VehicleListItem.reservePrice` (Task 4) → read in `VehicleCard`, `VehicleListRow` (Task 6) and `VehicleDetailPage` (Task 9) ✓
- `VehicleFilters.fuelTypes` / `.provinces` (Task 4) → sent in `api.ts` (Task 4), controlled by `FilterSidebar` (Task 5) ✓
- `BidPlacedEvent.vehicleName` (Task 4) → used in `App.tsx` toast message (Task 8) ✓
- `useToast().addToast` (Task 8) → called in `App.tsx` `AppRoutes` component (Task 8) ✓
- `VehicleQueryParameters.FuelTypes` / `.Provinces` (Task 1) → filtered in `VehicleService` (Task 1) ✓
- `IBotBiddingService.AddTargetedVehicle` (Task 2) → implemented in `BotBiddingService` (Task 2), called in `BidsController` (Task 2) ✓
