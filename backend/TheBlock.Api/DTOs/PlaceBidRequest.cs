using System.ComponentModel.DataAnnotations;
namespace TheBlock.Api.DTOs;
public class PlaceBidRequest
{
    [Required] public decimal Amount { get; set; }
    [Required, MinLength(1)] public string BidderName { get; set; } = default!;
}
