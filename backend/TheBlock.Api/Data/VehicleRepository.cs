using Microsoft.EntityFrameworkCore;
using TheBlock.Api.Models;

namespace TheBlock.Api.Data;

public class VehicleRepository(AppDbContext db) : IVehicleRepository
{
    public IQueryable<Vehicle> GetQueryable() => db.Vehicles.AsQueryable();

    public Task<Vehicle?> GetByIdWithBidsAsync(string id) =>
        db.Vehicles
            .Include(v => v.Bids.OrderByDescending(b => b.PlacedAt).Take(5))
            .FirstOrDefaultAsync(v => v.Id == id);
}
