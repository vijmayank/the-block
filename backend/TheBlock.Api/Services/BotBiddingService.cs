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

        var vehicles = (await ctx.Vehicles
            .Where(v => v.AuctionEnd > now && v.BidCount < 10)
            .ToListAsync())
            .OrderBy(_ => Random.Shared.Next())
            .Take(3)
            .ToList();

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
