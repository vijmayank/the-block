// backend/TheBlock.Api/Models/BidPlacedEvent.cs
namespace TheBlock.Api.Models;

public record BidPlacedEvent(
    string VehicleId,
    int BidId,
    decimal Amount,
    string BidderName,
    bool IsBot,
    int BidCount,
    DateTime PlacedAt,
    string VehicleName = ""
);
