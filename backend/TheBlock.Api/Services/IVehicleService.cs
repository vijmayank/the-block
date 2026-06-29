using TheBlock.Api.DTOs;

namespace TheBlock.Api.Services;

public interface IVehicleService
{
    Task<PagedResult<VehicleListDto>> GetVehiclesAsync(VehicleQueryParameters parameters);
    Task<VehicleDetailDto?> GetVehicleByIdAsync(string id);
}
