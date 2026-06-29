using Microsoft.AspNetCore.Mvc;
using TheBlock.Api.DTOs;
using TheBlock.Api.Services;

namespace TheBlock.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VehiclesController(IVehicleService vehicleService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetVehicles([FromQuery] VehicleQueryParameters parameters)
        => Ok(await vehicleService.GetVehiclesAsync(parameters));

    [HttpGet("{id}")]
    public async Task<IActionResult> GetVehicle(string id)
    {
        var result = await vehicleService.GetVehicleByIdAsync(id);
        return result is null ? NotFound() : Ok(result);
    }
}
