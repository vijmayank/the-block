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
            "priceAsc"  => query.OrderBy(v => v.CurrentBidAmount),
            "priceDesc" => query.OrderByDescending(v => v.CurrentBidAmount),
            "gradeDesc" => query.OrderByDescending(v => v.ConditionGrade),
            "newestBid" => query.OrderByDescending(v => v.BidCount),
            _           => query.OrderByDescending(v => v.BidCount)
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
