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
            query = query.Where(v => p.FuelTypes.Select(f => f.ToLower()).Contains(v.FuelType!.ToLower()));
        if (p.Provinces is { Count: > 0 })
            query = query.Where(v => p.Provinces.Select(pr => pr.ToLower()).Contains(v.Province!.ToLower()));
        if (p.MinPrice.HasValue)
            query = query.Where(v => v.CurrentBidAmount >= p.MinPrice.Value);
        if (p.MaxPrice.HasValue)
            query = query.Where(v => v.CurrentBidAmount <= p.MaxPrice.Value);
        if (p.MinGrade.HasValue)
            query = query.Where(v => v.ConditionGrade >= p.MinGrade.Value);
        if (p.TitleStatuses is { Count: > 0 })
            query = query.Where(v => p.TitleStatuses.Select(t => t.ToLower()).Contains(v.TitleStatus!.ToLower()));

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
