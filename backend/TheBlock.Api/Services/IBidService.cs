using TheBlock.Api.DTOs;

namespace TheBlock.Api.Services;

public interface IBidService
{
    Task<PlaceBidResult> PlaceBidAsync(string vehicleId, PlaceBidRequest req);
    Task<List<BidDto>> GetBidsAsync(string vehicleId);
}
