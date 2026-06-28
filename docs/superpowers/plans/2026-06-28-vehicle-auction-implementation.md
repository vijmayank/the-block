# Vehicle Auction Platform Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a full-stack vehicle auction platform with a React frontend, ASP.NET Core backend, SQLite persistence, SignalR real-time bidding, and Claude Haiku AI bots.

**Architecture:** ASP.NET Core 8 Web API seeds SQLite from `data/vehicles.json`, exposes REST endpoints for browsing and bidding, and broadcasts bid events via SignalR. React 18 consumes the API and maintains a live hub connection. Claude Haiku powers autonomous and reactive bot bidders; both API keys (Unsplash, Anthropic) are optional.

**Tech Stack:** React 18 · Vite · TypeScript · Tailwind CSS · shadcn/ui · `@microsoft/signalr` · ASP.NET Core 8 · EF Core 8 · SQLite · xUnit · Moq · Vitest · React Testing Library

## Global Constraints

- .NET 8 minimum; `dotnet new webapi` with controllers (not minimal API)
- React 18 minimum; Vite scaffold (`npm create vite@latest`)
- SQLite only — no Docker, no PostgreSQL
- CORS: allow `http://localhost:5173` in development
- API runs on `http://localhost:5000`; frontend dev server on `http://localhost:5173`
- All datetime stored/served as UTC
- `UNSPLASH_ACCESS_KEY` env var — optional; falls back to `placehold.co` URLs from JSON
- `ANTHROPIC_API_KEY` env var — optional; bot bidding is silently disabled without it
- SignalR hub route: `/hubs/bid`
- API prefix: `/api`
- Anthropic model config key: `Anthropic:Model`, default value `"claude-haiku-4-5"`

---

## File Structure

```
the-block/
├── backend/
│   ├── TheBlock.Api/
│   │   ├── Controllers/
│   │   │   ├── VehiclesController.cs
│   │   │   └── BidsController.cs
│   │   ├── Data/
│   │   │   ├── AppDbContext.cs
│   │   │   └── SeedData.cs
│   │   ├── DTOs/
│   │   │   ├── PagedResult.cs
│   │   │   ├── VehicleListDto.cs
│   │   │   ├── VehicleDetailDto.cs
│   │   │   ├── BidDto.cs
│   │   │   └── PlaceBidRequest.cs
│   │   ├── Hubs/
│   │   │   └── BidHub.cs
│   │   ├── Models/
│   │   │   ├── Vehicle.cs
│   │   │   ├── Bid.cs
│   │   │   ├── BidPlacedEvent.cs
│   │   │   └── VehicleJson.cs
│   │   ├── Services/
│   │   │   ├── IAnthropicService.cs
│   │   │   ├── AnthropicService.cs
│   │   │   ├── IBotBiddingService.cs
│   │   │   └── BotBiddingService.cs
│   │   └── Program.cs
│   ├── TheBlock.Tests/
│   │   ├── Controllers/
│   │   │   ├── VehiclesControllerTests.cs
│   │   │   └── BidsControllerTests.cs
│   │   └── Services/
│   │       └── AnthropicServiceTests.cs
│   └── TheBlock.sln
├── frontend/
│   ├── src/
│   │   ├── types/index.ts
│   │   ├── lib/api.ts
│   │   ├── hooks/useBidHub.ts
│   │   ├── components/
│   │   │   ├── VehicleCard.tsx
│   │   │   ├── FilterSidebar.tsx
│   │   │   ├── ImageCarousel.tsx
│   │   │   ├── BidPanel.tsx
│   │   │   └── BidFeed.tsx
│   │   ├── pages/
│   │   │   ├── InventoryPage.tsx
│   │   │   └── VehicleDetailPage.tsx
│   │   ├── __tests__/
│   │   │   ├── components/
│   │   │   │   ├── VehicleCard.test.tsx
│   │   │   │   ├── BidPanel.test.tsx
│   │   │   │   └── BidFeed.test.tsx
│   │   │   └── hooks/useBidHub.test.ts
│   │   ├── App.tsx
│   │   └── main.tsx
│   ├── vite.config.ts
│   └── vitest.config.ts
└── data/
    └── vehicles.json   (existing — do not modify)
```

---

## Phase 1 — Backend Foundation

**Deliverable:** Backend runs, Swagger shows two vehicle endpoints, 200 vehicles returned from SQLite.

---

### Task 1.1 — Scaffold .NET solution

**Files:**
- Create: `backend/TheBlock.sln`
- Create: `backend/TheBlock.Api/TheBlock.Api.csproj`
- Create: `backend/TheBlock.Tests/TheBlock.Tests.csproj`

- [ ] **Step 1: Create the solution and projects**

```bash
cd backend
dotnet new webapi -n TheBlock.Api -o TheBlock.Api --use-controllers
dotnet new xunit -n TheBlock.Tests -o TheBlock.Tests
dotnet new sln -n TheBlock
dotnet sln add TheBlock.Api/TheBlock.Api.csproj
dotnet sln add TheBlock.Tests/TheBlock.Tests.csproj
```

- [ ] **Step 2: Add project reference and NuGet packages**

```bash
cd TheBlock.Tests
dotnet add reference ../TheBlock.Api/TheBlock.Api.csproj
dotnet add package Moq
dotnet add package Microsoft.AspNetCore.Mvc.Testing
cd ../TheBlock.Api
dotnet add package Microsoft.EntityFrameworkCore.Sqlite
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add package Microsoft.EntityFrameworkCore.Tools
dotnet add package Swashbuckle.AspNetCore
cd ..
```

- [ ] **Step 3: Add EF Core SQLite to the test project**

```bash
cd TheBlock.Tests
dotnet add package Microsoft.EntityFrameworkCore.Sqlite
```

- [ ] **Step 4: Verify solution builds**

```bash
cd backend
dotnet build
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 5: Delete scaffold boilerplate**

Delete `TheBlock.Api/Controllers/WeatherForecastController.cs` and `TheBlock.Api/WeatherForecast.cs`.

- [ ] **Step 6: Commit**

```bash
git add backend/
git commit -m "chore: scaffold .NET solution with API and test projects"
```

---

### Task 1.2 — Models and DbContext

**Files:**
- Create: `backend/TheBlock.Api/Models/Vehicle.cs`
- Create: `backend/TheBlock.Api/Models/Bid.cs`
- Create: `backend/TheBlock.Api/Models/VehicleJson.cs`
- Create: `backend/TheBlock.Api/Models/BidPlacedEvent.cs`
- Create: `backend/TheBlock.Api/Data/AppDbContext.cs`

**Interfaces produced:**
- `Vehicle` entity with all fields from vehicles.json plus `ImageUrl`, `PlaceholderImages`, `AuctionEnd`, `CurrentBidAmount`, `BidCount`
- `Bid` entity with `Id`, `VehicleId`, `Amount`, `BidderName`, `IsBot`, `PlacedAt`
- `AppDbContext` with `Vehicles` and `Bids` DbSets

- [ ] **Step 1: Create Vehicle.cs**

```csharp
// backend/TheBlock.Api/Models/Vehicle.cs
using System.ComponentModel.DataAnnotations;

namespace TheBlock.Api.Models;

public class Vehicle
{
    [Key] public string Id { get; set; } = default!;
    public string Vin { get; set; } = default!;
    public string? Lot { get; set; }
    public int Year { get; set; }
    public string Make { get; set; } = default!;
    public string Model { get; set; } = default!;
    public string? Trim { get; set; }
    public string? BodyStyle { get; set; }
    public string? ExteriorColor { get; set; }
    public string? InteriorColor { get; set; }
    public string? Engine { get; set; }
    public string? Transmission { get; set; }
    public string? Drivetrain { get; set; }
    public string? FuelType { get; set; }
    public int OdometerKm { get; set; }
    public decimal ConditionGrade { get; set; }
    public string? ConditionReport { get; set; }
    public string DamageNotes { get; set; } = "[]";
    public string TitleStatus { get; set; } = "clean";
    public string? Province { get; set; }
    public string? City { get; set; }
    public DateTime AuctionStart { get; set; }
    public DateTime AuctionEnd { get; set; }
    public decimal StartingBid { get; set; }
    public decimal? ReservePrice { get; set; }
    public decimal? BuyNowPrice { get; set; }
    public string? SellingDealership { get; set; }
    public decimal CurrentBidAmount { get; set; }
    public int BidCount { get; set; }
    public string? ImageUrl { get; set; }
    public string PlaceholderImages { get; set; } = "[]";

    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
}
```

- [ ] **Step 2: Create Bid.cs**

```csharp
// backend/TheBlock.Api/Models/Bid.cs
namespace TheBlock.Api.Models;

public class Bid
{
    public int Id { get; set; }
    public string VehicleId { get; set; } = default!;
    public decimal Amount { get; set; }
    public string BidderName { get; set; } = default!;
    public bool IsBot { get; set; }
    public DateTime PlacedAt { get; set; } = DateTime.UtcNow;

    public Vehicle Vehicle { get; set; } = default!;
}
```

- [ ] **Step 3: Create VehicleJson.cs**

```csharp
// backend/TheBlock.Api/Models/VehicleJson.cs
using System.Text.Json.Serialization;

namespace TheBlock.Api.Models;

public class VehicleJson
{
    [JsonPropertyName("id")] public string Id { get; set; } = default!;
    [JsonPropertyName("vin")] public string Vin { get; set; } = default!;
    [JsonPropertyName("lot")] public string? Lot { get; set; }
    [JsonPropertyName("year")] public int Year { get; set; }
    [JsonPropertyName("make")] public string Make { get; set; } = default!;
    [JsonPropertyName("model")] public string Model { get; set; } = default!;
    [JsonPropertyName("trim")] public string? Trim { get; set; }
    [JsonPropertyName("body_style")] public string? BodyStyle { get; set; }
    [JsonPropertyName("exterior_color")] public string? ExteriorColor { get; set; }
    [JsonPropertyName("interior_color")] public string? InteriorColor { get; set; }
    [JsonPropertyName("engine")] public string? Engine { get; set; }
    [JsonPropertyName("transmission")] public string? Transmission { get; set; }
    [JsonPropertyName("drivetrain")] public string? Drivetrain { get; set; }
    [JsonPropertyName("fuel_type")] public string? FuelType { get; set; }
    [JsonPropertyName("odometer_km")] public int OdometerKm { get; set; }
    [JsonPropertyName("condition_grade")] public decimal ConditionGrade { get; set; }
    [JsonPropertyName("condition_report")] public string? ConditionReport { get; set; }
    [JsonPropertyName("damage_notes")] public List<string> DamageNotes { get; set; } = new();
    [JsonPropertyName("title_status")] public string TitleStatus { get; set; } = "clean";
    [JsonPropertyName("province")] public string? Province { get; set; }
    [JsonPropertyName("city")] public string? City { get; set; }
    [JsonPropertyName("auction_start")] public DateTime AuctionStart { get; set; }
    [JsonPropertyName("starting_bid")] public decimal StartingBid { get; set; }
    [JsonPropertyName("reserve_price")] public decimal? ReservePrice { get; set; }
    [JsonPropertyName("buy_now_price")] public decimal? BuyNowPrice { get; set; }
    [JsonPropertyName("images")] public List<string> Images { get; set; } = new();
    [JsonPropertyName("selling_dealership")] public string? SellingDealership { get; set; }
    [JsonPropertyName("current_bid")] public decimal? CurrentBid { get; set; }
    [JsonPropertyName("bid_count")] public int BidCount { get; set; }
}
```

- [ ] **Step 4: Create BidPlacedEvent.cs**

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
    DateTime PlacedAt
);
```

- [ ] **Step 5: Create AppDbContext.cs**

```csharp
// backend/TheBlock.Api/Data/AppDbContext.cs
using Microsoft.EntityFrameworkCore;
using TheBlock.Api.Models;

namespace TheBlock.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Bid> Bids => Set<Bid>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Bid>()
            .HasOne(b => b.Vehicle)
            .WithMany(v => v.Bids)
            .HasForeignKey(b => b.VehicleId);
    }
}
```

- [ ] **Step 6: Verify build**

```bash
cd backend && dotnet build
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 7: Commit**

```bash
git add backend/TheBlock.Api/Models/ backend/TheBlock.Api/Data/
git commit -m "feat: add Vehicle, Bid models and AppDbContext"
```

---

### Task 1.3 — SeedData

**Files:**
- Create: `backend/TheBlock.Api/Data/SeedData.cs`

**Interfaces consumed:** `AppDbContext`, `VehicleJson`, `Vehicle`

- [ ] **Step 1: Create SeedData.cs**

```csharp
// backend/TheBlock.Api/Data/SeedData.cs
using System.Text.Json;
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

        // Build Unsplash URL cache: (year,make,model) -> url
        var imageCache = new Dictionary<string, string?>();
        using var http = new HttpClient();

        var now = DateTime.UtcNow;
        // Normalize auction dates: earliest auction_start maps to now - 1 day,
        // preserving relative order
        var minStart = vehicleJsons.Min(v => v.AuctionStart);
        var offset = now.AddDays(-1) - minStart;

        var vehicles = new List<Vehicle>();
        foreach (var v in vehicleJsons)
        {
            var imageUrl = await ResolveImageUrlAsync(v, unsplashKey, imageCache, http, logger);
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
                ImageUrl = imageUrl,
                PlaceholderImages = JsonSerializer.Serialize(v.Images)
            });
        }

        context.Vehicles.AddRange(vehicles);
        await context.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} vehicles", vehicles.Count);
    }

    private static async Task<string?> ResolveImageUrlAsync(
        VehicleJson v,
        string? unsplashKey,
        Dictionary<string, string?> cache,
        HttpClient http,
        ILogger logger)
    {
        var fallback = v.Images.FirstOrDefault();

        if (string.IsNullOrEmpty(unsplashKey))
            return fallback;

        var cacheKey = $"{v.Year}:{v.Make}:{v.Model}";
        if (cache.TryGetValue(cacheKey, out var cached))
            return cached ?? fallback;

        var url = await TryUnsplashAsync(http, unsplashKey, $"{v.Year} {v.Make} {v.Model}", logger)
               ?? await TryUnsplashAsync(http, unsplashKey, $"{v.Make} {v.Model}", logger);

        cache[cacheKey] = url;
        return url ?? fallback;
    }

    private static async Task<string?> TryUnsplashAsync(
        HttpClient http, string key, string query, ILogger logger)
    {
        try
        {
            var encoded = Uri.EscapeDataString(query);
            var request = new HttpRequestMessage(HttpMethod.Get,
                $"https://api.unsplash.com/search/photos?query={encoded}&per_page=1&orientation=landscape");
            request.Headers.Add("Authorization", $"Client-ID {key}");

            var response = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return doc.RootElement
                .GetProperty("results")[0]
                .GetProperty("urls")
                .GetProperty("regular")
                .GetString();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Unsplash lookup failed for query '{Query}'", query);
            return null;
        }
    }
}
```

- [ ] **Step 2: Verify build**

```bash
cd backend && dotnet build
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 3: Commit**

```bash
git add backend/TheBlock.Api/Data/SeedData.cs
git commit -m "feat: add SeedData with Unsplash + placehold.co fallback"
```

---

### Task 1.4 — DTOs and VehiclesController

**Files:**
- Create: `backend/TheBlock.Api/DTOs/PagedResult.cs`
- Create: `backend/TheBlock.Api/DTOs/VehicleListDto.cs`
- Create: `backend/TheBlock.Api/DTOs/VehicleDetailDto.cs`
- Create: `backend/TheBlock.Api/DTOs/BidDto.cs`
- Create: `backend/TheBlock.Api/DTOs/PlaceBidRequest.cs`
- Create: `backend/TheBlock.Api/Controllers/VehiclesController.cs`
- Create: `backend/TheBlock.Tests/Controllers/VehiclesControllerTests.cs`
- Modify: `backend/TheBlock.Api/Program.cs`

**Interfaces produced:**
- `GET /api/vehicles?page&pageSize&search&make&bodyStyle&minPrice&maxPrice&minGrade&titleStatus&sort`
  → `PagedResult<VehicleListDto>`
- `GET /api/vehicles/{id}` → `VehicleDetailDto`

- [ ] **Step 1: Create DTOs**

```csharp
// backend/TheBlock.Api/DTOs/PagedResult.cs
namespace TheBlock.Api.DTOs;
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
```

```csharp
// backend/TheBlock.Api/DTOs/VehicleListDto.cs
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
}
```

```csharp
// backend/TheBlock.Api/DTOs/BidDto.cs
namespace TheBlock.Api.DTOs;
public class BidDto
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public string BidderName { get; set; } = default!;
    public bool IsBot { get; set; }
    public DateTime PlacedAt { get; set; }
}
```

```csharp
// backend/TheBlock.Api/DTOs/VehicleDetailDto.cs
namespace TheBlock.Api.DTOs;
public class VehicleDetailDto
{
    public string Id { get; set; } = default!;
    public string Vin { get; set; } = default!;
    public string? Lot { get; set; }
    public int Year { get; set; }
    public string Make { get; set; } = default!;
    public string Model { get; set; } = default!;
    public string? Trim { get; set; }
    public string? BodyStyle { get; set; }
    public string? ExteriorColor { get; set; }
    public string? InteriorColor { get; set; }
    public string? Engine { get; set; }
    public string? Transmission { get; set; }
    public string? Drivetrain { get; set; }
    public string? FuelType { get; set; }
    public int OdometerKm { get; set; }
    public decimal ConditionGrade { get; set; }
    public string? ConditionReport { get; set; }
    public List<string> DamageNotes { get; set; } = new();
    public string TitleStatus { get; set; } = default!;
    public string? City { get; set; }
    public string? Province { get; set; }
    public DateTime AuctionStart { get; set; }
    public DateTime AuctionEnd { get; set; }
    public decimal StartingBid { get; set; }
    public decimal? ReservePrice { get; set; }
    public decimal? BuyNowPrice { get; set; }
    public string? SellingDealership { get; set; }
    public decimal CurrentBidAmount { get; set; }
    public int BidCount { get; set; }
    public string? ImageUrl { get; set; }
    public List<string> PlaceholderImages { get; set; } = new();
    public List<BidDto> RecentBids { get; set; } = new();
}
```

```csharp
// backend/TheBlock.Api/DTOs/PlaceBidRequest.cs
using System.ComponentModel.DataAnnotations;
namespace TheBlock.Api.DTOs;
public class PlaceBidRequest
{
    [Required] public decimal Amount { get; set; }
    [Required, MinLength(1)] public string BidderName { get; set; } = default!;
}
```

- [ ] **Step 2: Write the failing tests**

```csharp
// backend/TheBlock.Tests/Controllers/VehiclesControllerTests.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheBlock.Api.Controllers;
using TheBlock.Api.Data;
using TheBlock.Api.DTOs;
using TheBlock.Api.Models;
using Xunit;

namespace TheBlock.Tests.Controllers;

public class VehiclesControllerTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly VehiclesController _sut;

    public VehiclesControllerTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        _context = new AppDbContext(options);
        _context.Database.OpenConnection();
        _context.Database.EnsureCreated();
        _sut = new VehiclesController(_context);
    }

    private Vehicle MakeVehicle(string id, string make = "Toyota", string bodyStyle = "Sedan",
        decimal currentBid = 10000, decimal grade = 3.5m, string title = "clean") => new()
    {
        Id = id, Vin = id, Year = 2020, Make = make, Model = "Camry",
        BodyStyle = bodyStyle, CurrentBidAmount = currentBid, ConditionGrade = grade,
        TitleStatus = title, AuctionEnd = DateTime.UtcNow.AddDays(3)
    };

    [Fact]
    public async Task GetVehicles_DefaultPage_Returns20Items()
    {
        _context.Vehicles.AddRange(
            Enumerable.Range(1, 25).Select(i => MakeVehicle($"id-{i}")));
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicles();

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
        Assert.Equal(20, paged.Items.Count);
        Assert.Equal(25, paged.Total);
        Assert.Equal(1, paged.Page);
    }

    [Fact]
    public async Task GetVehicles_FilterByMake_ReturnsMatchingOnly()
    {
        _context.Vehicles.Add(MakeVehicle("t1", make: "Toyota"));
        _context.Vehicles.Add(MakeVehicle("h1", make: "Honda"));
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicles(make: "Toyota");

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
        Assert.Single(paged.Items);
        Assert.Equal("Toyota", paged.Items[0].Make);
    }

    [Fact]
    public async Task GetVehicles_SearchByModel_ReturnsMatchingOnly()
    {
        _context.Vehicles.Add(MakeVehicle("c1", make: "Toyota"));
        _context.Vehicles.Add(MakeVehicle("h1", make: "Honda"));
        // Override model
        _context.Vehicles.Local["c1"].Model = "Camry";
        _context.Vehicles.Local["h1"].Model = "Civic";
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicles(search: "Camry");

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
        Assert.Single(paged.Items);
    }

    [Fact]
    public async Task GetVehicleById_ExistingId_ReturnsDetail()
    {
        _context.Vehicles.Add(MakeVehicle("v1"));
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicle("v1");

        var ok = Assert.IsType<OkObjectResult>(result);
        var detail = Assert.IsType<VehicleDetailDto>(ok.Value);
        Assert.Equal("v1", detail.Id);
    }

    [Fact]
    public async Task GetVehicleById_MissingId_Returns404()
    {
        var result = await _sut.GetVehicle("nonexistent");
        Assert.IsType<NotFoundResult>(result);
    }

    public void Dispose()
    {
        _context.Database.CloseConnection();
        _context.Dispose();
    }
}
```

- [ ] **Step 3: Run tests — expect compile failure (controller not created yet)**

```bash
cd backend && dotnet test --no-build 2>&1 | head -5
```

Expected: compile error referencing `VehiclesController`

- [ ] **Step 4: Create VehiclesController.cs**

```csharp
// backend/TheBlock.Api/Controllers/VehiclesController.cs
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheBlock.Api.Data;
using TheBlock.Api.DTOs;

namespace TheBlock.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VehiclesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetVehicles(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? make = null,
        [FromQuery] string? bodyStyle = null,
        [FromQuery] decimal? minPrice = null,
        [FromQuery] decimal? maxPrice = null,
        [FromQuery] decimal? minGrade = null,
        [FromQuery] string? titleStatus = null,
        [FromQuery] string? sort = null)
    {
        var query = db.Vehicles.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(v =>
                v.Make.Contains(search) || v.Model.Contains(search) ||
                v.Vin.Contains(search) || v.Year.ToString().Contains(search));

        if (!string.IsNullOrWhiteSpace(make))
            query = query.Where(v => v.Make == make);

        if (!string.IsNullOrWhiteSpace(bodyStyle))
            query = query.Where(v => v.BodyStyle == bodyStyle);

        if (minPrice.HasValue)
            query = query.Where(v => v.CurrentBidAmount >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(v => v.CurrentBidAmount <= maxPrice.Value);

        if (minGrade.HasValue)
            query = query.Where(v => v.ConditionGrade >= minGrade.Value);

        if (!string.IsNullOrWhiteSpace(titleStatus))
            query = query.Where(v => v.TitleStatus == titleStatus);

        query = sort switch
        {
            "priceAsc"   => query.OrderBy(v => v.CurrentBidAmount),
            "priceDesc"  => query.OrderByDescending(v => v.CurrentBidAmount),
            "gradeDesc"  => query.OrderByDescending(v => v.ConditionGrade),
            "newestBid"  => query.OrderByDescending(v => v.BidCount),
            _            => query.OrderByDescending(v => v.BidCount)
        };

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(v => new VehicleListDto
            {
                Id = v.Id, Year = v.Year, Make = v.Make, Model = v.Model,
                Trim = v.Trim, BodyStyle = v.BodyStyle, ExteriorColor = v.ExteriorColor,
                ConditionGrade = v.ConditionGrade, TitleStatus = v.TitleStatus,
                City = v.City, Province = v.Province,
                CurrentBidAmount = v.CurrentBidAmount, BidCount = v.BidCount,
                AuctionEnd = v.AuctionEnd, ImageUrl = v.ImageUrl
            })
            .ToListAsync();

        return Ok(new PagedResult<VehicleListDto>
        {
            Items = items, Total = total, Page = page, PageSize = pageSize
        });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetVehicle(string id)
    {
        var v = await db.Vehicles
            .Include(v => v.Bids.OrderByDescending(b => b.PlacedAt).Take(5))
            .FirstOrDefaultAsync(v => v.Id == id);

        if (v is null) return NotFound();

        var dto = new VehicleDetailDto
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

        return Ok(dto);
    }
}
```

- [ ] **Step 5: Wire up Program.cs**

```csharp
// backend/TheBlock.Api/Program.cs
using Microsoft.EntityFrameworkCore;
using TheBlock.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite("Data Source=auction.db"));

builder.Services.AddCors(opt =>
    opt.AddDefaultPolicy(p => p
        .WithOrigins("http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

// Seed on startup
using (var scope = app.Services.CreateScope())
{
    var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var cfg = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var log = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    ctx.Database.EnsureCreated();
    await SeedData.InitializeAsync(ctx, cfg, log);
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();
app.MapControllers();
app.Run();
```

- [ ] **Step 6: Fix the search test (VehiclesController.Local not valid — use inline model setup)**

Replace the search test body:

```csharp
[Fact]
public async Task GetVehicles_SearchByModel_ReturnsMatchingOnly()
{
    _context.Vehicles.Add(new Vehicle
    {
        Id = "c1", Vin = "c1", Year = 2020, Make = "Toyota", Model = "Camry",
        CurrentBidAmount = 10000, AuctionEnd = DateTime.UtcNow.AddDays(3)
    });
    _context.Vehicles.Add(new Vehicle
    {
        Id = "h1", Vin = "h1", Year = 2020, Make = "Honda", Model = "Civic",
        CurrentBidAmount = 8000, AuctionEnd = DateTime.UtcNow.AddDays(3)
    });
    await _context.SaveChangesAsync();

    var result = await _sut.GetVehicles(search: "Camry");

    var ok = Assert.IsType<OkObjectResult>(result);
    var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
    Assert.Single(paged.Items);
}
```

- [ ] **Step 7: Run tests — expect all pass**

```bash
cd backend && dotnet test
```

Expected:
```
Passed!  - Failed: 0, Passed: 5, Skipped: 0
```

- [ ] **Step 8: Run the API and verify Swagger**

```bash
cd backend/TheBlock.Api && dotnet run
```

Open `http://localhost:5000/swagger`. Verify `GET /api/vehicles` and `GET /api/vehicles/{id}` are listed.

- [ ] **Step 9: Commit**

```bash
git add backend/
git commit -m "feat: add VehiclesController with pagination, filtering, and search"
```

---

## Phase 2 — Bidding API

**Deliverable:** `POST /api/vehicles/{id}/bids` persists bids, validates amounts, and updates `CurrentBidAmount`/`BidCount`. `GET /api/vehicles/{id}/bids` returns bid history.

---

### Task 2.1 — BidsController

**Files:**
- Create: `backend/TheBlock.Api/Services/IBotBiddingService.cs`
- Create: `backend/TheBlock.Api/Controllers/BidsController.cs`
- Create: `backend/TheBlock.Tests/Controllers/BidsControllerTests.cs`
- Modify: `backend/TheBlock.Api/Program.cs` (register stub)

**Interfaces produced:**
- `POST /api/vehicles/{id}/bids` → `201 Created` with `BidDto`
- `GET /api/vehicles/{id}/bids` → `List<BidDto>` (last 20, newest first)

- [ ] **Step 1: Create IBotBiddingService.cs (stub for now)**

```csharp
// backend/TheBlock.Api/Services/IBotBiddingService.cs
namespace TheBlock.Api.Services;

public interface IBotBiddingService
{
    Task TriggerReactiveAsync(string vehicleId);
}

// Null implementation used until Phase 6
public class NullBotBiddingService : IBotBiddingService
{
    public Task TriggerReactiveAsync(string vehicleId) => Task.CompletedTask;
}
```

- [ ] **Step 2: Write the failing tests**

```csharp
// backend/TheBlock.Tests/Controllers/BidsControllerTests.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Moq;
using TheBlock.Api.Controllers;
using TheBlock.Api.Data;
using TheBlock.Api.DTOs;
using TheBlock.Api.Hubs;
using TheBlock.Api.Models;
using TheBlock.Api.Services;
using Xunit;

namespace TheBlock.Tests.Controllers;

public class BidsControllerTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly Mock<IHubContext<BidHub>> _mockHub;
    private readonly BidsController _sut;

    public BidsControllerTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        _context = new AppDbContext(options);
        _context.Database.OpenConnection();
        _context.Database.EnsureCreated();

        _mockHub = new Mock<IHubContext<BidHub>>();
        var mockClients = new Mock<IHubClients>();
        var mockProxy = new Mock<IClientProxy>();
        _mockHub.Setup(h => h.Clients).Returns(mockClients.Object);
        mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(mockProxy.Object);

        _sut = new BidsController(_context, _mockHub.Object, new NullBotBiddingService());
    }

    private async Task<Vehicle> AddVehicle(string id, decimal currentBid = 5000, int bidCount = 2)
    {
        var v = new Vehicle
        {
            Id = id, Vin = id, Year = 2020, Make = "Toyota", Model = "Camry",
            CurrentBidAmount = currentBid, BidCount = bidCount,
            AuctionEnd = DateTime.UtcNow.AddDays(3)
        };
        _context.Vehicles.Add(v);
        await _context.SaveChangesAsync();
        return v;
    }

    [Fact]
    public async Task PlaceBid_ValidAmount_Returns201WithBidDto()
    {
        await AddVehicle("v1", currentBid: 5000);
        var req = new PlaceBidRequest { Amount = 5200, BidderName = "Alice" };

        var result = await _sut.PlaceBid("v1", req);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        var dto = Assert.IsType<BidDto>(created.Value);
        Assert.Equal(5200, dto.Amount);
        Assert.Equal("Alice", dto.BidderName);
    }

    [Fact]
    public async Task PlaceBid_ValidAmount_UpdatesVehicleCurrentBidAndCount()
    {
        await AddVehicle("v1", currentBid: 5000, bidCount: 2);
        var req = new PlaceBidRequest { Amount = 5200, BidderName = "Alice" };

        await _sut.PlaceBid("v1", req);

        var vehicle = await _context.Vehicles.FindAsync("v1");
        Assert.Equal(5200, vehicle!.CurrentBidAmount);
        Assert.Equal(3, vehicle.BidCount);
    }

    [Fact]
    public async Task PlaceBid_AmountEqualToCurrent_Returns400()
    {
        await AddVehicle("v1", currentBid: 5000);
        var req = new PlaceBidRequest { Amount = 5000, BidderName = "Alice" };

        var result = await _sut.PlaceBid("v1", req);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task PlaceBid_AmountLessThanCurrent_Returns400()
    {
        await AddVehicle("v1", currentBid: 5000);
        var req = new PlaceBidRequest { Amount = 4999, BidderName = "Alice" };

        var result = await _sut.PlaceBid("v1", req);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task PlaceBid_VehicleNotFound_Returns404()
    {
        var req = new PlaceBidRequest { Amount = 5000, BidderName = "Alice" };

        var result = await _sut.PlaceBid("missing", req);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task PlaceBid_BroadcastsViaSignalR()
    {
        await AddVehicle("v1", currentBid: 5000);
        var mockClients = new Mock<IHubClients>();
        var mockProxy = new Mock<IClientProxy>();
        _mockHub.Setup(h => h.Clients).Returns(mockClients.Object);
        mockClients.Setup(c => c.Group("vehicle-v1")).Returns(mockProxy.Object);

        await _sut.PlaceBid("v1", new PlaceBidRequest { Amount = 5200, BidderName = "Alice" });

        mockProxy.Verify(p => p.SendCoreAsync(
            "BidPlaced",
            It.IsAny<object[]>(),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetBids_ReturnsLast20NewestFirst()
    {
        var v = await AddVehicle("v1");
        for (int i = 1; i <= 25; i++)
        {
            _context.Bids.Add(new Bid
            {
                VehicleId = "v1", Amount = 5000 + i * 100,
                BidderName = $"User{i}", PlacedAt = DateTime.UtcNow.AddMinutes(i)
            });
        }
        await _context.SaveChangesAsync();

        var result = await _sut.GetBids("v1");

        var ok = Assert.IsType<OkObjectResult>(result);
        var bids = Assert.IsType<List<BidDto>>(ok.Value);
        Assert.Equal(20, bids.Count);
        Assert.True(bids[0].PlacedAt > bids[1].PlacedAt); // newest first
    }

    public void Dispose()
    {
        _context.Database.CloseConnection();
        _context.Dispose();
    }
}
```

- [ ] **Step 3: Run tests — expect compile failure**

```bash
cd backend && dotnet build 2>&1 | grep -E "error|Error"
```

Expected: errors referencing `BidHub` and `BidsController`

- [ ] **Step 4: Create BidHub.cs (stub for Phase 3 — needed to compile now)**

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
}
```

- [ ] **Step 5: Create BidsController.cs**

```csharp
// backend/TheBlock.Api/Controllers/BidsController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TheBlock.Api.Data;
using TheBlock.Api.DTOs;
using TheBlock.Api.Hubs;
using TheBlock.Api.Models;
using TheBlock.Api.Services;

namespace TheBlock.Api.Controllers;

[ApiController]
[Route("api/vehicles/{vehicleId}/bids")]
public class BidsController(
    AppDbContext db,
    IHubContext<BidHub> hub,
    IBotBiddingService botBidding) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> PlaceBid(string vehicleId, [FromBody] PlaceBidRequest req)
    {
        var vehicle = await db.Vehicles.FindAsync(vehicleId);
        if (vehicle is null) return NotFound();

        if (req.Amount <= vehicle.CurrentBidAmount)
            return BadRequest(new { error = $"Bid must be greater than current bid of ${vehicle.CurrentBidAmount:N0}" });

        var bid = new Bid
        {
            VehicleId = vehicleId,
            Amount = req.Amount,
            BidderName = req.BidderName,
            IsBot = false,
            PlacedAt = DateTime.UtcNow
        };

        db.Bids.Add(bid);
        vehicle.CurrentBidAmount = req.Amount;
        vehicle.BidCount++;
        await db.SaveChangesAsync();

        var evt = new BidPlacedEvent(vehicleId, bid.Id, bid.Amount, bid.BidderName, false, vehicle.BidCount, bid.PlacedAt);
        await hub.Clients.Group($"vehicle-{vehicleId}").SendAsync("BidPlaced", evt);

        _ = botBidding.TriggerReactiveAsync(vehicleId);

        var dto = new BidDto
        {
            Id = bid.Id, Amount = bid.Amount,
            BidderName = bid.BidderName, IsBot = bid.IsBot, PlacedAt = bid.PlacedAt
        };

        return CreatedAtAction(nameof(GetBids), new { vehicleId }, dto);
    }

    [HttpGet]
    public async Task<IActionResult> GetBids(string vehicleId)
    {
        var bids = await db.Bids
            .Where(b => b.VehicleId == vehicleId)
            .OrderByDescending(b => b.PlacedAt)
            .Take(20)
            .Select(b => new BidDto
            {
                Id = b.Id, Amount = b.Amount,
                BidderName = b.BidderName, IsBot = b.IsBot, PlacedAt = b.PlacedAt
            })
            .ToListAsync();

        return Ok(bids);
    }
}
```

- [ ] **Step 6: Register services in Program.cs**

Add to `Program.cs` before `builder.Build()`:

```csharp
builder.Services.AddSignalR();
builder.Services.AddSingleton<IBotBiddingService, NullBotBiddingService>();
```

Add after `app.UseCors()`:

```csharp
app.MapHub<BidHub>("/hubs/bid");
```

Add the using:
```csharp
using TheBlock.Api.Hubs;
using TheBlock.Api.Services;
```

- [ ] **Step 7: Run all tests — expect all pass**

```bash
cd backend && dotnet test
```

Expected:
```
Passed!  - Failed: 0, Passed: 12, Skipped: 0
```

- [ ] **Step 8: Smoke test via curl**

```bash
# In one terminal: cd backend/TheBlock.Api && dotnet run
# In another terminal:
curl -s http://localhost:5000/api/vehicles?pageSize=1 | python -m json.tool | head -20
```

Expected: JSON with `items` array containing one vehicle.

- [ ] **Step 9: Commit**

```bash
git add backend/
git commit -m "feat: add BidsController with validation, persistence, and SignalR broadcast"
```

---

## Phase 3 — SignalR Real-Time

**Deliverable:** Two browser tabs viewing the same vehicle see bid updates in real time. BidHub is live; frontend `useBidHub` hook connects and receives `BidPlaced` events.

> **Note:** Full frontend integration is in Phase 5. This phase adds the `useBidHub` hook and a minimal test harness to prove SignalR works end-to-end before building the full UI.

---

### Task 3.1 — SignalR smoke test page

**Files:**
- Create: `backend/TheBlock.Api/wwwroot/signalr-test.html`
- Modify: `backend/TheBlock.Api/Program.cs` (enable static files)

- [ ] **Step 1: Enable static files in Program.cs**

Add `app.UseStaticFiles();` before `app.UseCors()` in `Program.cs`.
Add `using Microsoft.Extensions.FileProviders;` at the top.

- [ ] **Step 2: Create signalr-test.html**

```html
<!-- backend/TheBlock.Api/wwwroot/signalr-test.html -->
<!DOCTYPE html>
<html>
<head><title>SignalR Bid Test</title></head>
<body>
<h2>SignalR Bid Test</h2>
<p>Vehicle ID: <input id="vid" value="" placeholder="paste a vehicle id" style="width:320px"/></p>
<button onclick="join()">Join Auction</button>
<hr/>
<p>Place bid: Amount <input id="amount" type="number" value="100"/>
  Name <input id="name" value="Tester"/>
  <button onclick="placeBid()">Bid</button></p>
<hr/>
<h3>Live Feed</h3>
<ul id="feed"></ul>
<script src="https://cdn.jsdelivr.net/npm/@microsoft/signalr@8/dist/browser/signalr.min.js"></script>
<script>
  const conn = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/bid")
    .withAutomaticReconnect()
    .build();

  conn.on("BidPlaced", (evt) => {
    const li = document.createElement("li");
    li.textContent = `${evt.bidderName} bid $${evt.amount} (bot: ${evt.isBot})`;
    document.getElementById("feed").prepend(li);
  });

  conn.start().then(() => console.log("Connected"));

  function join() {
    const vid = document.getElementById("vid").value;
    conn.invoke("JoinVehicleGroup", vid);
    console.log("Joined vehicle-" + vid);
  }

  function placeBid() {
    const vid = document.getElementById("vid").value;
    const amount = parseFloat(document.getElementById("amount").value);
    const name = document.getElementById("name").value;
    fetch(`/api/vehicles/${vid}/bids`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ amount, bidderName: name })
    }).then(r => r.json()).then(console.log);
  }
</script>
</body>
</html>
```

- [ ] **Step 3: Run and verify SignalR works**

```bash
cd backend/TheBlock.Api && dotnet run
```

1. Open `http://localhost:5000/swagger`
2. Call `GET /api/vehicles?pageSize=1` — copy an `id` from the response
3. Open two tabs of `http://localhost:5000/signalr-test.html`
4. In both tabs: paste the vehicle `id` and click **Join Auction**
5. In tab 1: enter an amount higher than `currentBidAmount` and click **Bid**
6. Verify tab 2 shows the bid in its **Live Feed**

- [ ] **Step 4: Commit**

```bash
git add backend/TheBlock.Api/wwwroot/ backend/TheBlock.Api/Program.cs
git commit -m "feat: add SignalR test page to verify real-time bid broadcast"
```

---

## Phase 4 — Frontend Foundation + Inventory Page

**Deliverable:** React app runs at `http://localhost:5173`, shows a filterable/searchable grid of 200 vehicles, each card linking to a detail route.

---

### Task 4.1 — Scaffold React app

**Files:**
- Create: `frontend/` (Vite scaffold)
- Create: `frontend/vitest.config.ts`
- Create: `frontend/src/types/index.ts`

- [ ] **Step 1: Scaffold and install dependencies**

```bash
npm create vite@latest frontend -- --template react-ts
cd frontend
npm install
npm install tailwindcss @tailwindcss/vite
npm install @radix-ui/react-slot class-variance-authority clsx tailwind-merge lucide-react
npm install @microsoft/signalr
npm install react-router-dom
npm install -D vitest @testing-library/react @testing-library/user-event @testing-library/jest-dom jsdom
```

- [ ] **Step 2: Configure Tailwind in vite.config.ts**

```typescript
// frontend/vite.config.ts
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    proxy: {
      '/api': 'http://localhost:5000',
      '/hubs': { target: 'http://localhost:5000', ws: true },
    },
  },
})
```

- [ ] **Step 3: Add Tailwind to index.css**

```css
/* frontend/src/index.css */
@import "tailwindcss";
```

- [ ] **Step 4: Create vitest.config.ts**

```typescript
// frontend/vitest.config.ts
import { defineConfig } from 'vitest/config'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/__tests__/setup.ts'],
    globals: true,
  },
})
```

- [ ] **Step 5: Create test setup file**

```typescript
// frontend/src/__tests__/setup.ts
import '@testing-library/jest-dom'
```

- [ ] **Step 6: Add test script to package.json**

In `frontend/package.json`, add to `"scripts"`:
```json
"test": "vitest run",
"test:watch": "vitest"
```

- [ ] **Step 7: Create shared TypeScript types**

```typescript
// frontend/src/types/index.ts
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
  placeholderImages: string[]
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
}

export interface VehicleFilters {
  search?: string
  make?: string
  bodyStyle?: string
  minPrice?: number
  maxPrice?: number
  minGrade?: number
  titleStatus?: string
  sort?: string
  page?: number
}
```

- [ ] **Step 8: Create api.ts**

```typescript
// frontend/src/lib/api.ts
import type { PagedResult, VehicleDetail, VehicleFilters, VehicleListItem, BidItem } from '../types'

const BASE = '/api'

export async function getVehicles(filters: VehicleFilters = {}): Promise<PagedResult<VehicleListItem>> {
  const params = new URLSearchParams()
  if (filters.search)     params.set('search', filters.search)
  if (filters.make)       params.set('make', filters.make)
  if (filters.bodyStyle)  params.set('bodyStyle', filters.bodyStyle)
  if (filters.minPrice != null) params.set('minPrice', String(filters.minPrice))
  if (filters.maxPrice != null) params.set('maxPrice', String(filters.maxPrice))
  if (filters.minGrade != null) params.set('minGrade', String(filters.minGrade))
  if (filters.titleStatus) params.set('titleStatus', filters.titleStatus)
  if (filters.sort)       params.set('sort', filters.sort)
  if (filters.page)       params.set('page', String(filters.page))
  params.set('pageSize', '20')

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

- [ ] **Step 9: Verify frontend builds**

```bash
cd frontend && npm run build
```

Expected: `built in Xs` with no errors.

- [ ] **Step 10: Commit**

```bash
git add frontend/
git commit -m "feat: scaffold React+Vite frontend with TypeScript, Tailwind, and api.ts"
```

---

### Task 4.2 — VehicleCard, FilterSidebar, and InventoryPage

**Files:**
- Create: `frontend/src/components/VehicleCard.tsx`
- Create: `frontend/src/components/FilterSidebar.tsx`
- Create: `frontend/src/pages/InventoryPage.tsx`
- Create: `frontend/src/__tests__/components/VehicleCard.test.tsx`
- Create: `frontend/src/__tests__/components/FilterSidebar.test.tsx`
- Modify: `frontend/src/App.tsx`

- [ ] **Step 1: Write failing tests for VehicleCard**

```typescript
// frontend/src/__tests__/components/VehicleCard.test.tsx
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { VehicleCard } from '../../components/VehicleCard'
import type { VehicleListItem } from '../../types'

const vehicle: VehicleListItem = {
  id: 'v1', year: 2021, make: 'Toyota', model: 'Camry', trim: 'SE',
  bodyStyle: 'Sedan', exteriorColor: 'Silver', conditionGrade: 3.5,
  titleStatus: 'clean', city: 'Toronto', province: 'Ontario',
  currentBidAmount: 15000, bidCount: 5,
  auctionEnd: new Date(Date.now() + 86400000).toISOString(),
  imageUrl: 'https://example.com/car.jpg',
}

const wrap = (ui: React.ReactElement) =>
  render(<MemoryRouter>{ui}</MemoryRouter>)

test('renders year make model', () => {
  wrap(<VehicleCard vehicle={vehicle} />)
  expect(screen.getByText(/2021 Toyota Camry/)).toBeInTheDocument()
})

test('renders current bid amount', () => {
  wrap(<VehicleCard vehicle={vehicle} />)
  expect(screen.getByText(/15,000/)).toBeInTheDocument()
})

test('renders bid count', () => {
  wrap(<VehicleCard vehicle={vehicle} />)
  expect(screen.getByText(/5 bid/)).toBeInTheDocument()
})

test('renders province badge', () => {
  wrap(<VehicleCard vehicle={vehicle} />)
  expect(screen.getByText('Ontario')).toBeInTheDocument()
})

test('links to vehicle detail page', () => {
  wrap(<VehicleCard vehicle={vehicle} />)
  expect(screen.getByRole('link')).toHaveAttribute('href', '/vehicles/v1')
})
```

- [ ] **Step 2: Run tests — expect failure**

```bash
cd frontend && npm test 2>&1 | tail -5
```

Expected: `Cannot find module '../../components/VehicleCard'`

- [ ] **Step 3: Create VehicleCard.tsx**

```typescript
// frontend/src/components/VehicleCard.tsx
import { Link } from 'react-router-dom'
import type { VehicleListItem } from '../types'

interface Props { vehicle: VehicleListItem }

export function VehicleCard({ vehicle }: Props) {
  const timeLeft = getTimeLeft(vehicle.auctionEnd)
  const gradeColor = vehicle.conditionGrade >= 4 ? 'bg-green-500'
    : vehicle.conditionGrade >= 3 ? 'bg-yellow-500' : 'bg-red-500'

  return (
    <Link to={`/vehicles/${vehicle.id}`} className="group block rounded-xl overflow-hidden shadow-sm hover:shadow-md transition-shadow bg-white border border-slate-200">
      <div className="aspect-[4/3] overflow-hidden bg-slate-100">
        {vehicle.imageUrl
          ? <img src={vehicle.imageUrl} alt={`${vehicle.year} ${vehicle.make} ${vehicle.model}`}
              className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-300" />
          : <div className="w-full h-full flex items-center justify-center bg-gradient-to-br from-slate-200 to-slate-400">
              <span className="text-slate-600 font-medium text-sm text-center px-2">
                {vehicle.year} {vehicle.make} {vehicle.model}
              </span>
            </div>
        }
      </div>
      <div className="p-4 space-y-2">
        <div className="flex items-start justify-between gap-2">
          <h3 className="font-semibold text-slate-900 leading-tight">
            {vehicle.year} {vehicle.make} {vehicle.model}
            {vehicle.trim && <span className="text-slate-500 font-normal"> {vehicle.trim}</span>}
          </h3>
          <span className={`inline-block w-2.5 h-2.5 rounded-full mt-1 flex-shrink-0 ${gradeColor}`} title={`Grade ${vehicle.conditionGrade}`} />
        </div>
        <p className="text-2xl font-bold text-slate-900">${vehicle.currentBidAmount.toLocaleString()}</p>
        <div className="flex items-center gap-2 flex-wrap">
          <span className="text-xs text-slate-500">{vehicle.bidCount} bid{vehicle.bidCount !== 1 ? 's' : ''}</span>
          <span className="text-xs text-slate-400">·</span>
          <span className="text-xs bg-slate-100 text-slate-600 px-2 py-0.5 rounded-full">{vehicle.province}</span>
          {vehicle.titleStatus !== 'clean' && (
            <span className="text-xs bg-amber-100 text-amber-700 px-2 py-0.5 rounded-full capitalize">{vehicle.titleStatus}</span>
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

- [ ] **Step 4: Write FilterSidebar test**

```typescript
// frontend/src/__tests__/components/FilterSidebar.test.tsx
import { render, screen, fireEvent } from '@testing-library/react'
import { FilterSidebar } from '../../components/FilterSidebar'

const makes = ['Toyota', 'Honda', 'Ford']

test('renders make options', () => {
  render(<FilterSidebar makes={makes} filters={{}} onChange={() => {}} />)
  makes.forEach(m => expect(screen.getByLabelText(m)).toBeInTheDocument())
})

test('calls onChange with make when checkbox clicked', () => {
  const onChange = vi.fn()
  render(<FilterSidebar makes={makes} filters={{}} onChange={onChange} />)
  fireEvent.click(screen.getByLabelText('Toyota'))
  expect(onChange).toHaveBeenCalledWith(expect.objectContaining({ make: 'Toyota' }))
})

test('calls onChange with undefined make when same make unchecked', () => {
  const onChange = vi.fn()
  render(<FilterSidebar makes={makes} filters={{ make: 'Toyota' }} onChange={onChange} />)
  fireEvent.click(screen.getByLabelText('Toyota'))
  expect(onChange).toHaveBeenCalledWith(expect.objectContaining({ make: undefined }))
})
```

- [ ] **Step 5: Create FilterSidebar.tsx**

```typescript
// frontend/src/components/FilterSidebar.tsx
import type { VehicleFilters } from '../types'

const BODY_STYLES = ['Sedan', 'SUV', 'Truck', 'Hatchback', 'Coupe']
const TITLE_STATUSES = ['clean', 'rebuilt', 'salvage']

interface Props {
  makes: string[]
  filters: VehicleFilters
  onChange: (f: VehicleFilters) => void
}

export function FilterSidebar({ makes, filters, onChange }: Props) {
  const update = (patch: Partial<VehicleFilters>) => onChange({ ...filters, ...patch, page: 1 })

  return (
    <aside className="w-60 flex-shrink-0 space-y-6">
      <section>
        <h3 className="text-xs font-semibold text-slate-500 uppercase tracking-wider mb-3">Make</h3>
        <div className="space-y-2">
          {makes.map(m => (
            <label key={m} className="flex items-center gap-2 cursor-pointer text-sm text-slate-700">
              <input type="checkbox" className="rounded"
                checked={filters.make === m}
                onChange={() => update({ make: filters.make === m ? undefined : m })}
              />
              {m}
            </label>
          ))}
        </div>
      </section>

      <section>
        <h3 className="text-xs font-semibold text-slate-500 uppercase tracking-wider mb-3">Body Style</h3>
        <div className="flex flex-wrap gap-2">
          {BODY_STYLES.map(b => (
            <button key={b}
              className={`text-xs px-3 py-1 rounded-full border transition-colors ${
                filters.bodyStyle === b ? 'bg-slate-900 text-white border-slate-900' : 'border-slate-200 text-slate-600 hover:border-slate-400'
              }`}
              onClick={() => update({ bodyStyle: filters.bodyStyle === b ? undefined : b })}>
              {b}
            </button>
          ))}
        </div>
      </section>

      <section>
        <h3 className="text-xs font-semibold text-slate-500 uppercase tracking-wider mb-3">Title Status</h3>
        <div className="flex flex-wrap gap-2">
          {TITLE_STATUSES.map(t => (
            <button key={t}
              className={`text-xs px-3 py-1 rounded-full border capitalize transition-colors ${
                filters.titleStatus === t ? 'bg-slate-900 text-white border-slate-900' : 'border-slate-200 text-slate-600 hover:border-slate-400'
              }`}
              onClick={() => update({ titleStatus: filters.titleStatus === t ? undefined : t })}>
              {t}
            </button>
          ))}
        </div>
      </section>

      <section>
        <h3 className="text-xs font-semibold text-slate-500 uppercase tracking-wider mb-3">Min Grade</h3>
        <input type="range" min="1" max="5" step="0.5"
          value={filters.minGrade ?? 1}
          onChange={e => update({ minGrade: parseFloat(e.target.value) === 1 ? undefined : parseFloat(e.target.value) })}
          className="w-full" />
        <p className="text-xs text-slate-500 mt-1">{filters.minGrade ?? 1}+ / 5</p>
      </section>
    </aside>
  )
}
```

- [ ] **Step 6: Create InventoryPage.tsx**

```typescript
// frontend/src/pages/InventoryPage.tsx
import { useEffect, useState } from 'react'
import { getVehicles } from '../lib/api'
import { VehicleCard } from '../components/VehicleCard'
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

  useEffect(() => {
    setLoading(true)
    getVehicles(filters).then(r => {
      setResult(r)
      // Collect unique makes for sidebar on first load
      if (makes.length === 0) {
        getVehicles({ pageSize: 200 } as VehicleFilters).then(all => {
          const unique = [...new Set(all.items.map(v => v.make))].sort()
          setMakes(unique)
        })
      }
    }).finally(() => setLoading(false))
  }, [filters])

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
        </div>

        <div className="flex gap-8">
          <FilterSidebar makes={makes} filters={filters} onChange={setFilters} />

          <main className="flex-1">
            {loading ? (
              <p className="text-slate-400 text-sm">Loading…</p>
            ) : (
              <>
                <p className="text-xs text-slate-400 mb-4">{result?.total} vehicles</p>
                <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5">
                  {result?.items.map(v => <VehicleCard key={v.id} vehicle={v} />)}
                </div>

                {totalPages > 1 && (
                  <div className="flex gap-2 mt-8 justify-center">
                    {Array.from({ length: totalPages }, (_, i) => i + 1).map(p => (
                      <button key={p}
                        className={`w-8 h-8 text-sm rounded ${(filters.page ?? 1) === p ? 'bg-slate-900 text-white' : 'border border-slate-200 text-slate-600 hover:border-slate-400'}`}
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

- [ ] **Step 7: Wire up App.tsx with routing**

```typescript
// frontend/src/App.tsx
import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { InventoryPage } from './pages/InventoryPage'

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<InventoryPage />} />
        <Route path="/vehicles/:id" element={<div>Detail coming in Phase 5</div>} />
      </Routes>
    </BrowserRouter>
  )
}
```

- [ ] **Step 8: Run tests**

```bash
cd frontend && npm test
```

Expected: all VehicleCard and FilterSidebar tests pass.

- [ ] **Step 9: Run dev server and verify inventory**

```bash
# Terminal 1: cd backend/TheBlock.Api && dotnet run
# Terminal 2:
cd frontend && npm run dev
```

Open `http://localhost:5173`. Verify: vehicle grid loads, filters work, search reduces results.

- [ ] **Step 10: Commit**

```bash
git add frontend/
git commit -m "feat: add inventory page with vehicle grid, search, and filters"
```

---

## Phase 5 — Vehicle Detail Page + Bidding UI

**Deliverable:** Vehicle detail page shows specs, live bid feed, and a bid form. Placing a bid updates the feed in real time via SignalR across tabs.

---

### Task 5.1 — useBidHub hook

**Files:**
- Create: `frontend/src/hooks/useBidHub.ts`
- Create: `frontend/src/__tests__/hooks/useBidHub.test.ts`

- [ ] **Step 1: Write the failing test**

```typescript
// frontend/src/__tests__/hooks/useBidHub.test.ts
import { renderHook, act } from '@testing-library/react'
import { vi } from 'vitest'

// Mock @microsoft/signalr
vi.mock('@microsoft/signalr', () => {
  const mockConnection = {
    on: vi.fn(),
    off: vi.fn(),
    start: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn().mockResolvedValue(undefined),
    invoke: vi.fn().mockResolvedValue(undefined),
    state: 'Connected',
  }
  return {
    HubConnectionBuilder: vi.fn(() => ({
      withUrl: vi.fn().mockReturnThis(),
      withAutomaticReconnect: vi.fn().mockReturnThis(),
      build: vi.fn(() => mockConnection),
    })),
    HubConnectionState: { Connected: 'Connected' },
    __mockConnection: mockConnection,
  }
})

import { useBidHub } from '../../hooks/useBidHub'
import type { BidPlacedEvent } from '../../types'

test('calls onBid when BidPlaced event fires', async () => {
  const onBid = vi.fn()
  const signalr = await import('@microsoft/signalr')
  const mockConn = (signalr as any).__mockConnection

  renderHook(() => useBidHub('vehicle-1', onBid))

  // Simulate server calling BidPlaced
  const handler = mockConn.on.mock.calls.find(([name]: [string]) => name === 'BidPlaced')?.[1]
  const evt: BidPlacedEvent = {
    vehicleId: 'vehicle-1', bidId: 1, amount: 5500,
    bidderName: 'Alice', isBot: false, bidCount: 3,
    placedAt: new Date().toISOString(),
  }
  act(() => handler(evt))

  expect(onBid).toHaveBeenCalledWith(evt)
})

test('joins vehicle group on mount', async () => {
  const signalr = await import('@microsoft/signalr')
  const mockConn = (signalr as any).__mockConnection

  renderHook(() => useBidHub('vehicle-1', vi.fn()))

  await act(async () => {})
  expect(mockConn.invoke).toHaveBeenCalledWith('JoinVehicleGroup', 'vehicle-1')
})
```

- [ ] **Step 2: Run test — expect failure**

```bash
cd frontend && npm test 2>&1 | grep -E "FAIL|Cannot find"
```

Expected: `Cannot find module '../../hooks/useBidHub'`

- [ ] **Step 3: Create useBidHub.ts**

```typescript
// frontend/src/hooks/useBidHub.ts
import { useEffect, useRef } from 'react'
import * as signalR from '@microsoft/signalr'
import type { BidPlacedEvent } from '../types'

export function useBidHub(vehicleId: string, onBid: (evt: BidPlacedEvent) => void) {
  const connRef = useRef<signalR.HubConnection | null>(null)
  const onBidRef = useRef(onBid)
  onBidRef.current = onBid

  useEffect(() => {
    const conn = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/bid')
      .withAutomaticReconnect()
      .build()

    connRef.current = conn

    conn.on('BidPlaced', (evt: BidPlacedEvent) => onBidRef.current(evt))

    conn.start()
      .then(() => conn.invoke('JoinVehicleGroup', vehicleId))
      .catch(console.error)

    return () => {
      conn.invoke('LeaveVehicleGroup', vehicleId).catch(() => {})
      conn.stop()
    }
  }, [vehicleId])
}
```

- [ ] **Step 4: Run tests — expect pass**

```bash
cd frontend && npm test
```

Expected: all tests pass.

---

### Task 5.2 — Detail page components and route

**Files:**
- Create: `frontend/src/components/ImageCarousel.tsx`
- Create: `frontend/src/components/BidPanel.tsx`
- Create: `frontend/src/components/BidFeed.tsx`
- Create: `frontend/src/pages/VehicleDetailPage.tsx`
- Create: `frontend/src/__tests__/components/BidPanel.test.tsx`
- Create: `frontend/src/__tests__/components/BidFeed.test.tsx`
- Modify: `frontend/src/App.tsx`

- [ ] **Step 1: Write BidPanel tests**

```typescript
// frontend/src/__tests__/components/BidPanel.test.tsx
import { render, screen, fireEvent } from '@testing-library/react'
import { BidPanel } from '../../components/BidPanel'

const baseProps = {
  currentBid: 5000,
  bidCount: 3,
  auctionEnd: new Date(Date.now() + 86400000).toISOString(),
  onBid: vi.fn(),
  loading: false,
  error: null,
}

test('renders current bid amount', () => {
  render(<BidPanel {...baseProps} />)
  expect(screen.getByText(/5,000/)).toBeInTheDocument()
})

test('submit disabled when amount not greater than current bid', () => {
  render(<BidPanel {...baseProps} />)
  const amountInput = screen.getByPlaceholderText(/amount/i)
  fireEvent.change(amountInput, { target: { value: '4999' } })
  expect(screen.getByRole('button', { name: /place bid/i })).toBeDisabled()
})

test('submit disabled when bidder name is empty', () => {
  render(<BidPanel {...baseProps} />)
  // amount default is currentBid + 100 = 5100, so amount is valid
  // but name is empty by default
  expect(screen.getByRole('button', { name: /place bid/i })).toBeDisabled()
})

test('calls onBid with amount and name when form submitted', () => {
  const onBid = vi.fn()
  render(<BidPanel {...baseProps} onBid={onBid} />)
  fireEvent.change(screen.getByPlaceholderText(/your name/i), { target: { value: 'Alice' } })
  fireEvent.change(screen.getByPlaceholderText(/amount/i), { target: { value: '5200' } })
  fireEvent.click(screen.getByRole('button', { name: /place bid/i }))
  expect(onBid).toHaveBeenCalledWith(5200, 'Alice')
})

test('shows error message when error prop is set', () => {
  render(<BidPanel {...baseProps} error="Bid must be higher" />)
  expect(screen.getByText('Bid must be higher')).toBeInTheDocument()
})
```

- [ ] **Step 2: Write BidFeed tests**

```typescript
// frontend/src/__tests__/components/BidFeed.test.tsx
import { render, screen } from '@testing-library/react'
import { BidFeed } from '../../components/BidFeed'
import type { BidItem } from '../../types'

const bids: BidItem[] = [
  { id: 2, amount: 5200, bidderName: 'BotAlpha', isBot: true,  placedAt: new Date().toISOString() },
  { id: 1, amount: 5000, bidderName: 'Alice',    isBot: false, placedAt: new Date(Date.now() - 60000).toISOString() },
]

test('renders all bids', () => {
  render(<BidFeed bids={bids} />)
  expect(screen.getByText(/BotAlpha/)).toBeInTheDocument()
  expect(screen.getByText(/Alice/)).toBeInTheDocument()
})

test('shows bot indicator for bot bids', () => {
  render(<BidFeed bids={bids} />)
  expect(screen.getByTitle('AI bidder')).toBeInTheDocument()
})

test('renders empty state when no bids', () => {
  render(<BidFeed bids={[]} />)
  expect(screen.getByText(/no bids yet/i)).toBeInTheDocument()
})
```

- [ ] **Step 3: Run tests — expect failure**

```bash
cd frontend && npm test 2>&1 | grep FAIL
```

Expected: failures for BidPanel and BidFeed.

- [ ] **Step 4: Create BidPanel.tsx**

```typescript
// frontend/src/components/BidPanel.tsx
import { useState } from 'react'

interface Props {
  currentBid: number
  bidCount: number
  auctionEnd: string
  onBid: (amount: number, bidderName: string) => void
  loading: boolean
  error: string | null
}

export function BidPanel({ currentBid, bidCount, auctionEnd, onBid, loading, error }: Props) {
  const [amount, setAmount] = useState(currentBid + 100)
  const [name, setName] = useState('')

  const isValid = amount > currentBid && name.trim().length > 0
  const timeLeft = getTimeLeft(auctionEnd)

  return (
    <div className="bg-white border border-slate-200 rounded-xl p-6 space-y-4">
      <div>
        <p className="text-xs text-slate-500 uppercase tracking-wider">Current Bid</p>
        <p className="text-4xl font-bold text-slate-900">${currentBid.toLocaleString()}</p>
        <p className="text-sm text-slate-500 mt-1">{bidCount} bid{bidCount !== 1 ? 's' : ''} · {timeLeft}</p>
      </div>

      <div className="space-y-3">
        <input
          type="text"
          placeholder="Your name"
          className="w-full border border-slate-200 rounded-lg px-4 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-slate-300"
          value={name}
          onChange={e => setName(e.target.value)}
        />
        <input
          type="number"
          placeholder="Amount"
          className="w-full border border-slate-200 rounded-lg px-4 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-slate-300"
          value={amount}
          onChange={e => setAmount(Number(e.target.value))}
        />
        {error && <p className="text-sm text-red-600">{error}</p>}
        <button
          disabled={!isValid || loading}
          onClick={() => onBid(amount, name.trim())}
          className="w-full bg-slate-900 text-white py-3 rounded-lg text-sm font-medium hover:bg-slate-700 disabled:opacity-40 disabled:cursor-not-allowed transition-colors">
          {loading ? 'Placing bid…' : 'Place Bid'}
        </button>
      </div>
    </div>
  )
}

function getTimeLeft(end: string): string {
  const ms = new Date(end).getTime() - Date.now()
  if (ms <= 0) return 'Ended'
  const h = Math.floor(ms / 3600000)
  if (h < 24) return `${h}h left`
  return `${Math.floor(h / 24)}d left`
}
```

- [ ] **Step 5: Create BidFeed.tsx**

```typescript
// frontend/src/components/BidFeed.tsx
import type { BidItem } from '../types'

interface Props { bids: BidItem[] }

export function BidFeed({ bids }: Props) {
  if (bids.length === 0) return <p className="text-sm text-slate-400">No bids yet — be the first!</p>

  return (
    <ul className="space-y-2 max-h-64 overflow-y-auto pr-1">
      {bids.map(b => (
        <li key={b.id} className="flex items-center justify-between text-sm py-2 border-b border-slate-100 last:border-0">
          <span className="flex items-center gap-1.5 text-slate-700 font-medium">
            {b.isBot && <span title="AI bidder" className="text-slate-400 text-xs">🤖</span>}
            {b.bidderName}
          </span>
          <span className="font-semibold text-slate-900">${b.amount.toLocaleString()}</span>
          <span className="text-xs text-slate-400">{relativeTime(b.placedAt)}</span>
        </li>
      ))}
    </ul>
  )
}

function relativeTime(iso: string): string {
  const s = Math.floor((Date.now() - new Date(iso).getTime()) / 1000)
  if (s < 60) return 'just now'
  if (s < 3600) return `${Math.floor(s / 60)}m ago`
  return `${Math.floor(s / 3600)}h ago`
}
```

- [ ] **Step 6: Create ImageCarousel.tsx**

```typescript
// frontend/src/components/ImageCarousel.tsx
import { useState } from 'react'

interface Props { images: string[]; alt: string }

export function ImageCarousel({ images, alt }: Props) {
  const [idx, setIdx] = useState(0)

  if (images.length === 0) {
    return (
      <div className="w-full aspect-video bg-gradient-to-br from-slate-200 to-slate-400 rounded-xl flex items-center justify-center">
        <span className="text-slate-500 text-sm">{alt}</span>
      </div>
    )
  }

  return (
    <div className="relative rounded-xl overflow-hidden">
      <img src={images[idx]} alt={`${alt} photo ${idx + 1}`}
        className="w-full aspect-video object-cover" />
      {images.length > 1 && (
        <div className="absolute bottom-3 left-0 right-0 flex justify-center gap-1.5">
          {images.map((_, i) => (
            <button key={i} onClick={() => setIdx(i)}
              className={`w-2 h-2 rounded-full transition-colors ${i === idx ? 'bg-white' : 'bg-white/50'}`} />
          ))}
        </div>
      )}
    </div>
  )
}
```

- [ ] **Step 7: Create VehicleDetailPage.tsx**

```typescript
// frontend/src/pages/VehicleDetailPage.tsx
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
  const [toast, setToast] = useState<string | null>(null)

  useEffect(() => {
    if (!id) return
    Promise.all([getVehicle(id), getVehicleBids(id)]).then(([v, b]) => {
      setVehicle(v)
      setBids(b)
    }).finally(() => setLoading(false))
  }, [id])

  useBidHub(id!, (evt: BidPlacedEvent) => {
    setVehicle(v => v ? { ...v, currentBidAmount: evt.amount, bidCount: evt.bidCount } : v)
    setBids(prev => [{ id: evt.bidId, amount: evt.amount, bidderName: evt.bidderName, isBot: evt.isBot, placedAt: evt.placedAt }, ...prev].slice(0, 20))
    setToast(`${evt.bidderName} bid $${evt.amount.toLocaleString()}`)
    setTimeout(() => setToast(null), 4000)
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

  const images = vehicle.imageUrl
    ? [vehicle.imageUrl]
    : vehicle.placeholderImages

  const damageNotes: string[] = Array.isArray(vehicle.damageNotes) ? vehicle.damageNotes : []

  return (
    <div className="min-h-screen bg-white">
      <header className="border-b border-slate-200 px-8 py-4 flex items-center gap-4">
        <Link to="/" className="text-sm text-slate-500 hover:text-slate-900">← Back</Link>
        <h1 className="font-bold text-slate-900">{vehicle.year} {vehicle.make} {vehicle.model}</h1>
      </header>

      {toast && (
        <div className="fixed top-4 right-4 bg-slate-900 text-white px-4 py-3 rounded-lg text-sm shadow-lg z-50 animate-in fade-in">
          {toast}
        </div>
      )}

      <div className="max-w-6xl mx-auto px-8 py-8 flex gap-8">
        {/* Left column */}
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
                  <div key={n} className={`h-2 w-8 rounded-full ${n <= vehicle.conditionGrade ? 'bg-slate-900' : 'bg-slate-200'}`} />
                ))}
              </div>
              <span className="text-sm text-slate-600">{vehicle.conditionGrade} / 5</span>
            </div>
            {vehicle.conditionReport && <p className="text-sm text-slate-600 leading-relaxed">{vehicle.conditionReport}</p>}
            {damageNotes.length > 0 && (
              <div className="flex flex-wrap gap-2 mt-3">
                {damageNotes.map((note, i) => (
                  <span key={i} className="text-xs bg-amber-50 text-amber-700 border border-amber-200 px-3 py-1 rounded-full">{note}</span>
                ))}
              </div>
            )}
          </section>
        </div>

        {/* Right sticky column */}
        <div className="w-80 flex-shrink-0 space-y-4 sticky top-6 self-start">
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

- [ ] **Step 8: Update App.tsx with detail route**

```typescript
// frontend/src/App.tsx
import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { InventoryPage } from './pages/InventoryPage'
import { VehicleDetailPage } from './pages/VehicleDetailPage'

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<InventoryPage />} />
        <Route path="/vehicles/:id" element={<VehicleDetailPage />} />
      </Routes>
    </BrowserRouter>
  )
}
```

- [ ] **Step 9: Run all frontend tests**

```bash
cd frontend && npm test
```

Expected: all tests pass.

- [ ] **Step 10: Run end-to-end and verify real-time updates**

With backend and frontend running, open two browser tabs on the same vehicle detail page. Place a bid in one tab — verify the bid feed updates in both.

- [ ] **Step 11: Commit**

```bash
git add frontend/
git commit -m "feat: add vehicle detail page with bidding UI and real-time SignalR feed"
```

---

## Phase 6 — Claude Haiku Bot Bidding

**Deliverable:** Bots react to human bids within 1–3s and bid autonomously every 30s. App works identically when `ANTHROPIC_API_KEY` is absent.

---

### Task 6.1 — AnthropicService

**Files:**
- Create: `backend/TheBlock.Api/Services/IAnthropicService.cs`
- Create: `backend/TheBlock.Api/Services/AnthropicService.cs`
- Create: `backend/TheBlock.Tests/Services/AnthropicServiceTests.cs`

**Interfaces produced:**
- `IAnthropicService.EvaluateBidAsync(Vehicle) → Task<BotBidDecision?>`
- `BotBidDecision(bool ShouldBid, decimal Amount, string Reasoning)`

- [ ] **Step 1: Write the failing tests**

```csharp
// backend/TheBlock.Tests/Services/AnthropicServiceTests.cs
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TheBlock.Api.Models;
using TheBlock.Api.Services;
using Xunit;

namespace TheBlock.Tests.Services;

public class AnthropicServiceTests
{
    private static AnthropicService BuildService(string responseBody, HttpStatusCode status = HttpStatusCode.OK)
    {
        var handler = new MockHttpMessageHandler(status, responseBody);
        var http = new HttpClient(handler);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ANTHROPIC_API_KEY"] = "test-key",
                ["Anthropic:Model"] = "claude-haiku-4-5"
            })
            .Build();
        return new AnthropicService(http, config, NullLogger<AnthropicService>.Instance);
    }

    private static string AnthropicResponse(string content) => JsonSerializer.Serialize(new
    {
        content = new[] { new { type = "text", text = content } }
    });

    private static Vehicle TestVehicle() => new()
    {
        Id = "v1", Year = 2020, Make = "Toyota", Model = "Camry",
        CurrentBidAmount = 10000, StartingBid = 8000, ReservePrice = 15000m,
        ConditionGrade = 3.5m, OdometerKm = 80000, TitleStatus = "clean",
        BidCount = 3, City = "Toronto", Province = "Ontario"
    };

    [Fact]
    public async Task EvaluateBidAsync_ShouldBidTrue_ReturnsBotBidDecision()
    {
        var json = AnthropicResponse("""{ "shouldBid": true, "amount": 10500, "reasoning": "Good deal" }""");
        var sut = BuildService(json);

        var result = await sut.EvaluateBidAsync(TestVehicle());

        Assert.NotNull(result);
        Assert.True(result!.ShouldBid);
        Assert.Equal(10500m, result.Amount);
    }

    [Fact]
    public async Task EvaluateBidAsync_ShouldBidFalse_ReturnsFalseDecision()
    {
        var json = AnthropicResponse("""{ "shouldBid": false, "amount": 0, "reasoning": "Too expensive" }""");
        var sut = BuildService(json);

        var result = await sut.EvaluateBidAsync(TestVehicle());

        Assert.NotNull(result);
        Assert.False(result!.ShouldBid);
    }

    [Fact]
    public async Task EvaluateBidAsync_JsonInMarkdown_ParsesCorrectly()
    {
        var json = AnthropicResponse("Sure! Here is my decision:\n```json\n{ \"shouldBid\": true, \"amount\": 11000, \"reasoning\": \"test\" }\n```");
        var sut = BuildService(json);

        var result = await sut.EvaluateBidAsync(TestVehicle());

        Assert.NotNull(result);
        Assert.True(result!.ShouldBid);
        Assert.Equal(11000m, result.Amount);
    }

    [Fact]
    public async Task EvaluateBidAsync_ApiReturnsError_ReturnsNull()
    {
        var sut = BuildService("Internal Server Error", HttpStatusCode.InternalServerError);

        var result = await sut.EvaluateBidAsync(TestVehicle());

        Assert.Null(result);
    }

    [Fact]
    public async Task EvaluateBidAsync_NoApiKey_ReturnsNull()
    {
        var handler = new MockHttpMessageHandler(HttpStatusCode.OK, "");
        var http = new HttpClient(handler);
        var config = new ConfigurationBuilder().Build(); // no key
        var sut = new AnthropicService(http, config, NullLogger<AnthropicService>.Instance);

        var result = await sut.EvaluateBidAsync(TestVehicle());

        Assert.Null(result);
    }
}

public class MockHttpMessageHandler(HttpStatusCode status, string body) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        => Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });
}
```

- [ ] **Step 2: Run tests — expect compile failure**

```bash
cd backend && dotnet build 2>&1 | grep error
```

Expected: `AnthropicService` not found.

- [ ] **Step 3: Create IAnthropicService.cs**

```csharp
// backend/TheBlock.Api/Services/IAnthropicService.cs
using TheBlock.Api.Models;

namespace TheBlock.Api.Services;

public interface IAnthropicService
{
    Task<BotBidDecision?> EvaluateBidAsync(Vehicle vehicle);
}

public record BotBidDecision(bool ShouldBid, decimal Amount, string Reasoning);
```

- [ ] **Step 4: Create AnthropicService.cs**

```csharp
// backend/TheBlock.Api/Services/AnthropicService.cs
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TheBlock.Api.Models;

namespace TheBlock.Api.Services;

public class AnthropicService(HttpClient http, IConfiguration config, ILogger<AnthropicService> logger)
    : IAnthropicService
{
    private readonly string? _apiKey =
        config["ANTHROPIC_API_KEY"] ?? Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
    private readonly string _model = config["Anthropic:Model"] ?? "claude-haiku-4-5";

    public async Task<BotBidDecision?> EvaluateBidAsync(Vehicle vehicle)
    {
        if (string.IsNullOrEmpty(_apiKey)) return null;

        var prompt = $"""
            You are a vehicle auction bot deciding whether to bid on this vehicle.

            Vehicle: {vehicle.Year} {vehicle.Make} {vehicle.Model} {vehicle.Trim}
            Odometer: {vehicle.OdometerKm}km | Condition Grade: {vehicle.ConditionGrade}/5
            Condition notes: {vehicle.ConditionReport}
            Title status: {vehicle.TitleStatus}
            Location: {vehicle.City}, {vehicle.Province}

            Auction state:
            - Current bid: ${vehicle.CurrentBidAmount}
            - Starting bid: ${vehicle.StartingBid}
            - Reserve price: {(vehicle.ReservePrice.HasValue ? "$" + vehicle.ReservePrice : "none")}
            - Buy-now price: {(vehicle.BuyNowPrice.HasValue ? "$" + vehicle.BuyNowPrice : "none")}
            - Number of bids so far: {vehicle.BidCount}

            Should you bid? Bots bid when current price is below 80% of estimated market value.
            Increment by $100-$2000 depending on vehicle price tier.

            Respond ONLY with valid JSON:
            {{ "shouldBid": boolean, "amount": number, "reasoning": string }}
            If shouldBid is false, amount should be 0.
            """;

        var body = new
        {
            model = _model,
            max_tokens = 256,
            messages = new[] { new { role = "user", content = prompt } }
        };

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages");
            request.Headers.Add("x-api-key", _apiKey);
            request.Headers.Add("anthropic-version", "2023-06-01");
            request.Content = JsonContent.Create(body);

            var response = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Anthropic API returned {Status}", response.StatusCode);
                return null;
            }

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var text = doc.RootElement
                .GetProperty("content")[0]
                .GetProperty("text")
                .GetString();

            return text is null ? null : ParseDecision(text);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Haiku call failed for vehicle {Id}", vehicle.Id);
            return null;
        }
    }

    private static BotBidDecision? ParseDecision(string text)
    {
        try
        {
            var start = text.IndexOf('{');
            var end = text.LastIndexOf('}');
            if (start == -1 || end == -1) return null;

            using var doc = JsonDocument.Parse(text[start..(end + 1)]);
            var root = doc.RootElement;
            return new BotBidDecision(
                root.GetProperty("shouldBid").GetBoolean(),
                root.GetProperty("amount").GetDecimal(),
                root.GetProperty("reasoning").GetString() ?? "");
        }
        catch { return null; }
    }
}
```

- [ ] **Step 5: Run AnthropicService tests**

```bash
cd backend && dotnet test --filter "AnthropicServiceTests"
```

Expected: `Passed! - Failed: 0, Passed: 5`

---

### Task 6.2 — BotBiddingService and final wiring

**Files:**
- Create: `backend/TheBlock.Api/Services/BotBiddingService.cs`
- Modify: `backend/TheBlock.Api/Program.cs`

- [ ] **Step 1: Create BotBiddingService.cs**

```csharp
// backend/TheBlock.Api/Services/BotBiddingService.cs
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
        await Task.Delay(Random.Shared.Next(1000, 3000));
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

        var vehicles = await ctx.Vehicles
            .Where(v => v.AuctionEnd > now && v.BidCount < 10)
            .OrderBy(_ => Guid.NewGuid())
            .Take(3)
            .ToListAsync();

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

        var evt = new BidPlacedEvent(vehicle.Id, bid.Id, bid.Amount, botName, true, vehicle.BidCount, bid.PlacedAt);
        await hub.Clients.Group($"vehicle-{vehicle.Id}").SendAsync("BidPlaced", evt);
        logger.LogInformation("Bot {Name} bid ${Amount} on {Id}", botName, decision.Amount, vehicle.Id);
    }
}
```

- [ ] **Step 2: Replace NullBotBiddingService with BotBiddingService in Program.cs**

Replace:
```csharp
builder.Services.AddSingleton<IBotBiddingService, NullBotBiddingService>();
```

With:
```csharp
builder.Services.AddHttpClient<IAnthropicService, AnthropicService>();
builder.Services.AddSingleton<IBotBiddingService, BotBiddingService>();
builder.Services.AddHostedService(sp => (BotBiddingService)sp.GetRequiredService<IBotBiddingService>());
```

Add using at top of Program.cs:
```csharp
using TheBlock.Api.Services;
```

- [ ] **Step 3: Run all tests to confirm nothing regressed**

```bash
cd backend && dotnet test
```

Expected: all tests still pass.

- [ ] **Step 4: Run with Anthropic key and verify bot behavior**

```bash
cd backend/TheBlock.Api
ANTHROPIC_API_KEY=your_key dotnet run
```

Open the frontend at `http://localhost:5173`. Open a vehicle detail page, place a bid. Within 3 seconds, a bot bid should appear in the feed.

- [ ] **Step 5: Verify graceful degradation without key**

```bash
cd backend/TheBlock.Api && dotnet run  # no ANTHROPIC_API_KEY set
```

Place bids normally. No bots appear. No errors in console. `Warning` logs show `"Haiku call skipped — no API key"` (via the null return path in `AnthropicService`).

- [ ] **Step 6: Final commit**

```bash
git add backend/
git commit -m "feat: add Claude Haiku bot bidding with autonomous and reactive triggers"
```

---

## Self-Review Checklist

- [x] **Spec coverage:** Vehicle list/filter, detail, bidding, SignalR, Haiku bots, Unsplash fallback, responsive layout — all covered across phases
- [x] **No placeholders:** All steps contain actual code, commands, and expected output
- [x] **Type consistency:** `BidPlacedEvent`, `BotBidDecision`, `IBotBiddingService.TriggerReactiveAsync`, `IAnthropicService.EvaluateBidAsync` — names consistent throughout
- [x] **Gaps checked:** `SeedData` path to `vehicles.json` uses `AppContext.BaseDirectory` traversal — valid for `dotnet run` from `TheBlock.Api/` directory; note this in SUBMISSION.md
