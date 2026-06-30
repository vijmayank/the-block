using Microsoft.EntityFrameworkCore;
using TheBlock.Api.Models;

namespace TheBlock.Api.Data;

public class BidRepository(AppDbContext db) : IBidRepository
{
    public async Task<Vehicle?> FindVehicleAsync(string vehicleId)
        => await db.Vehicles.FindAsync(vehicleId);

    public async Task CommitBidAsync(Bid bid)
    {
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
    }

    public Task<List<Bid>> GetRecentBidsAsync(string vehicleId, int take = 20) =>
        db.Bids
            .Where(b => b.VehicleId == vehicleId)
            .OrderByDescending(b => b.PlacedAt)
            .Take(take)
            .ToListAsync();
}
