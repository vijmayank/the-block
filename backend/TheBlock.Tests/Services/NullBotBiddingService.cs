// backend/TheBlock.Tests/Services/NullBotBiddingService.cs
using TheBlock.Api.Services;

namespace TheBlock.Tests.Services;

public class NullBotBiddingService : IBotBiddingService
{
    public Task TriggerReactiveAsync(string vehicleId) => Task.CompletedTask;
    public void AddTargetedVehicle(string vehicleId) { }
}
