// backend/TheBlock.Api/Services/IBotBiddingService.cs
namespace TheBlock.Api.Services;

public interface IBotBiddingService
{
    Task TriggerReactiveAsync(string vehicleId);
    void AddTargetedVehicle(string vehicleId);
}
