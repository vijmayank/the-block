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

        botBidding.AddTargetedVehicle(vehicleId);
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
