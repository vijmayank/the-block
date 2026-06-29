using TheBlock.Api.Models;

namespace TheBlock.Api.Data;

public interface IVehicleRepository
{
    IQueryable<Vehicle> GetQueryable();
    Task<Vehicle?> GetByIdWithBidsAsync(string id);
}
