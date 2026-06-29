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
