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
    private CancellationToken _ct = CancellationToken.None;

    public void AddTargetedVehicle(string vehicleId)
        => _targetedVehicleIds.TryAdd(vehicleId, true);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        _ct = ct;
        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            try { await RunAutonomousAsync(); }
            catch (Exception ex) { logger.LogWarning(ex, "Autonomous bot cycle failed"); }
        }
    }

    public async Task TriggerReactiveAsync(string vehicleId)
    {
        try
        {
            await Task.Delay(Random.Shared.Next(3000, 10000), _ct);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        using var scope = services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hub = scope.ServiceProvider.GetRequiredService<IHubContext<BidHub>>();
        var vehicle = await ctx.Vehicles.FindAsync(vehicleId);
        if (vehicle is not null)
            await TryBotBidAsync(vehicle, ctx, hub, forceBid: true);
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

    private async Task TryBotBidAsync(Vehicle vehicle, AppDbContext ctx, IHubContext<BidHub> hub, bool forceBid = false)
    {
        var decision = await anthropic.EvaluateBidAsync(vehicle);

        decimal amount;
        if (decision is not null && decision.ShouldBid && decision.Amount > vehicle.CurrentBidAmount)
            amount = decision.Amount;
        else if (forceBid)
            amount = vehicle.CurrentBidAmount + 100;
        else
            return;

        var botName = BotNames[vehicle.BidCount % BotNames.Length];
        var bid = new Bid
        {
            VehicleId = vehicle.Id, Amount = amount,
            BidderName = botName, IsBot = true, PlacedAt = DateTime.UtcNow
        };

        ctx.Bids.Add(bid);
        vehicle.CurrentBidAmount = amount;
        vehicle.BidCount++;
        await ctx.SaveChangesAsync();

        var vehicleName = $"{vehicle.Year} {vehicle.Make} {vehicle.Model}";
        var evt = new BidPlacedEvent(vehicle.Id, bid.Id, bid.Amount, botName, true,
            vehicle.BidCount, bid.PlacedAt, vehicleName);

        await hub.Clients.Group($"vehicle-{vehicle.Id}").SendAsync("BidPlaced", evt);
        await hub.Clients.Group("global-bot-bids").SendAsync("BotBidPlaced", evt);
        logger.LogInformation("Bot {Name} bid ${Amount} on {Id}", botName, amount, vehicle.Id);
    }
}
