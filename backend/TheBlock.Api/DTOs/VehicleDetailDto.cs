namespace TheBlock.Api.DTOs;
public class VehicleDetailDto
{
    public string Id { get; set; } = default!;
    public string Vin { get; set; } = default!;
    public string? Lot { get; set; }
    public int Year { get; set; }
    public string Make { get; set; } = default!;
    public string Model { get; set; } = default!;
    public string? Trim { get; set; }
    public string? BodyStyle { get; set; }
    public string? ExteriorColor { get; set; }
    public string? InteriorColor { get; set; }
    public string? Engine { get; set; }
    public string? Transmission { get; set; }
    public string? Drivetrain { get; set; }
    public string? FuelType { get; set; }
    public int OdometerKm { get; set; }
    public decimal ConditionGrade { get; set; }
    public string? ConditionReport { get; set; }
    public List<string> DamageNotes { get; set; } = new();
    public string TitleStatus { get; set; } = default!;
    public string? City { get; set; }
    public string? Province { get; set; }
    public DateTime AuctionStart { get; set; }
    public DateTime AuctionEnd { get; set; }
    public decimal StartingBid { get; set; }
    public decimal? ReservePrice { get; set; }
    public decimal? BuyNowPrice { get; set; }
    public string? SellingDealership { get; set; }
    public decimal CurrentBidAmount { get; set; }
    public int BidCount { get; set; }
    public string? ImageUrl { get; set; }
    public List<string> PlaceholderImages { get; set; } = new();
    public List<BidDto> RecentBids { get; set; } = new();
}
