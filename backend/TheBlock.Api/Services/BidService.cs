using Microsoft.AspNetCore.SignalR;
using TheBlock.Api.Data;
using TheBlock.Api.DTOs;
using TheBlock.Api.Hubs;
using TheBlock.Api.Models;

namespace TheBlock.Api.Services;

public class BidService(
    IBidRepository repo,
    IHubContext<BidHub> hub,
    IBotBiddingService botBidding) : IBidService
{
    public async Task<PlaceBidResult> PlaceBidAsync(string vehicleId, PlaceBidRequest req)
    {
        var vehicle = await repo.FindVehicleAsync(vehicleId);
        if (vehicle is null)
            return new PlaceBidResult(null, null, VehicleNotFound: true);

        if (req.Amount <= vehicle.CurrentBidAmount)
            return new PlaceBidResult(null,
                $"Bid must be greater than current bid of ${vehicle.CurrentBidAmount:N0}",
                VehicleNotFound: false);

        var bid = new Bid
        {
            VehicleId = vehicleId,
            Amount = req.Amount,
            BidderName = req.BidderName,
            IsBot = false,
            PlacedAt = DateTime.UtcNow
        };

        vehicle.CurrentBidAmount = req.Amount;
        vehicle.BidCount++;
        await repo.CommitBidAsync(bid);

        var evt = new BidPlacedEvent(vehicleId, bid.Id, bid.Amount, bid.BidderName, false, vehicle.BidCount, bid.PlacedAt);
        await hub.Clients.Group($"vehicle-{vehicleId}").SendAsync("BidPlaced", evt);

        botBidding.AddTargetedVehicle(vehicleId);
        _ = botBidding.TriggerReactiveAsync(vehicleId);

        return new PlaceBidResult(
            new BidDto { Id = bid.Id, Amount = bid.Amount, BidderName = bid.BidderName, IsBot = bid.IsBot, PlacedAt = bid.PlacedAt },
            null,
            VehicleNotFound: false);
    }

    public async Task<List<BidDto>> GetBidsAsync(string vehicleId)
    {
        var bids = await repo.GetRecentBidsAsync(vehicleId);
        return bids.Select(b => new BidDto
        {
            Id = b.Id, Amount = b.Amount,
            BidderName = b.BidderName, IsBot = b.IsBot, PlacedAt = b.PlacedAt
        }).ToList();
    }
}
