namespace TheBlock.Api.DTOs;

public record PlaceBidResult(BidDto? Bid, string? ValidationError, bool VehicleNotFound);
