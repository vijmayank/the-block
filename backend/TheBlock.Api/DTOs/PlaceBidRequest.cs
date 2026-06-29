using System.ComponentModel.DataAnnotations;
namespace TheBlock.Api.DTOs;
public class PlaceBidRequest
{
    [Required, Range(0.01, (double)decimal.MaxValue)] public decimal Amount { get; set; }
    [Required, MinLength(1)] public string BidderName { get; set; } = default!;
}
