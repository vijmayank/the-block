using TheBlock.Api.Models;

namespace TheBlock.Api.Data;

public interface IBidRepository
{
    Task<Vehicle?> FindVehicleAsync(string vehicleId);
    Task CommitBidAsync(Bid bid);
    Task<List<Bid>> GetRecentBidsAsync(string vehicleId, int take = 20);
}
