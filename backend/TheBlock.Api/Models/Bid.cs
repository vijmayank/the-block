// backend/TheBlock.Api/Models/Bid.cs
namespace TheBlock.Api.Models;

public class Bid
{
    public int Id { get; set; }
    public string VehicleId { get; set; } = default!;
    public decimal Amount { get; set; }
    public string BidderName { get; set; } = default!;
    public bool IsBot { get; set; }
    public DateTime PlacedAt { get; set; } = DateTime.UtcNow;

    public Vehicle Vehicle { get; set; } = default!;
}
