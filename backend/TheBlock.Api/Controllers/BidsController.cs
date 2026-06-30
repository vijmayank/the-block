using Microsoft.AspNetCore.Mvc;
using TheBlock.Api.DTOs;
using TheBlock.Api.Services;

namespace TheBlock.Api.Controllers;

[ApiController]
[Route("api/vehicles/{vehicleId}/bids")]
public class BidsController(IBidService bidService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> PlaceBid(string vehicleId, [FromBody] PlaceBidRequest req)
    {
        var result = await bidService.PlaceBidAsync(vehicleId, req);
        if (result.VehicleNotFound) return NotFound();
        if (result.ValidationError is not null) return BadRequest(new { error = result.ValidationError });
        return CreatedAtAction(nameof(GetBids), new { vehicleId }, result.Bid);
    }

    [HttpGet]
    public async Task<IActionResult> GetBids(string vehicleId)
        => Ok(await bidService.GetBidsAsync(vehicleId));
}
