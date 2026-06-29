// backend/TheBlock.Api/Services/IBotBiddingService.cs
namespace TheBlock.Api.Services;

public interface IBotBiddingService
{
    Task TriggerReactiveAsync(string vehicleId);
}

// Null implementation used until Phase 6
public class NullBotBiddingService : IBotBiddingService
{
    public Task TriggerReactiveAsync(string vehicleId) => Task.CompletedTask;
}
