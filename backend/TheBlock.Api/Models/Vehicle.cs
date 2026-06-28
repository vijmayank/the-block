// backend/TheBlock.Api/Models/Vehicle.cs
using System.ComponentModel.DataAnnotations;

namespace TheBlock.Api.Models;

public class Vehicle
{
    [Key] public string Id { get; set; } = default!;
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
    public string DamageNotes { get; set; } = "[]";
    public string TitleStatus { get; set; } = "clean";
    public string? Province { get; set; }
    public string? City { get; set; }
    public DateTime AuctionStart { get; set; }
    public DateTime AuctionEnd { get; set; }
    public decimal StartingBid { get; set; }
    public decimal? ReservePrice { get; set; }
    public decimal? BuyNowPrice { get; set; }
    public string? SellingDealership { get; set; }
    public decimal CurrentBidAmount { get; set; }
    public int BidCount { get; set; }
    public string? ImageUrl { get; set; }
    public string PlaceholderImages { get; set; } = "[]";

    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
}
