namespace TheBlock.Api.DTOs;
public class BidDto
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public string BidderName { get; set; } = default!;
    public bool IsBot { get; set; }
    public DateTime PlacedAt { get; set; }
}
