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
