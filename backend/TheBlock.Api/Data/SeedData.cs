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
               ?? await TryUnsplashAsync(http, unsplashKey, $"{v.Make} {v.Model}", logger)
               ?? await TryUnsplashAsync(http, unsplashKey, $"{v.Make} car", logger);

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
            var results = doc.RootElement.GetProperty("results");
            if (results.GetArrayLength() == 0) return null;
            return results[0]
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
