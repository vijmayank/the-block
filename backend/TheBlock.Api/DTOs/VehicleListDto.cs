namespace TheBlock.Api.DTOs;

public class VehicleListDto
{
    public string Id { get; set; } = default!;
    public int Year { get; set; }
    public string Make { get; set; } = default!;
    public string Model { get; set; } = default!;
    public string? Trim { get; set; }
    public string? BodyStyle { get; set; }
    public string? ExteriorColor { get; set; }
    public decimal ConditionGrade { get; set; }
    public string TitleStatus { get; set; } = default!;
    public string? City { get; set; }
    public string? Province { get; set; }
    public decimal CurrentBidAmount { get; set; }
    public int BidCount { get; set; }
    public DateTime AuctionEnd { get; set; }
    public string? ImageUrl { get; set; }
    public decimal? ReservePrice { get; set; }
    public int ImageCount { get; set; }
    public List<string> PlaceholderImages { get; set; } = new();
}
