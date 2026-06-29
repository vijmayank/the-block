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
