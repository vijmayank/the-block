// backend/TheBlock.Api/Models/VehicleJson.cs
using System.Text.Json.Serialization;

namespace TheBlock.Api.Models;

public class VehicleJson
{
    [JsonPropertyName("id")] public string Id { get; set; } = default!;
    [JsonPropertyName("vin")] public string Vin { get; set; } = default!;
    [JsonPropertyName("lot")] public string? Lot { get; set; }
    [JsonPropertyName("year")] public int Year { get; set; }
    [JsonPropertyName("make")] public string Make { get; set; } = default!;
    [JsonPropertyName("model")] public string Model { get; set; } = default!;
    [JsonPropertyName("trim")] public string? Trim { get; set; }
    [JsonPropertyName("body_style")] public string? BodyStyle { get; set; }
    [JsonPropertyName("exterior_color")] public string? ExteriorColor { get; set; }
    [JsonPropertyName("interior_color")] public string? InteriorColor { get; set; }
    [JsonPropertyName("engine")] public string? Engine { get; set; }
    [JsonPropertyName("transmission")] public string? Transmission { get; set; }
    [JsonPropertyName("drivetrain")] public string? Drivetrain { get; set; }
    [JsonPropertyName("fuel_type")] public string? FuelType { get; set; }
    [JsonPropertyName("odometer_km")] public int OdometerKm { get; set; }
    [JsonPropertyName("condition_grade")] public decimal ConditionGrade { get; set; }
    [JsonPropertyName("condition_report")] public string? ConditionReport { get; set; }
    [JsonPropertyName("damage_notes")] public List<string> DamageNotes { get; set; } = new();
    [JsonPropertyName("title_status")] public string TitleStatus { get; set; } = "clean";
    [JsonPropertyName("province")] public string? Province { get; set; }
    [JsonPropertyName("city")] public string? City { get; set; }
    [JsonPropertyName("auction_start")] public DateTime AuctionStart { get; set; }
    [JsonPropertyName("starting_bid")] public decimal StartingBid { get; set; }
    [JsonPropertyName("reserve_price")] public decimal? ReservePrice { get; set; }
    [JsonPropertyName("buy_now_price")] public decimal? BuyNowPrice { get; set; }
    [JsonPropertyName("images")] public List<string> Images { get; set; } = new();
    [JsonPropertyName("selling_dealership")] public string? SellingDealership { get; set; }
    [JsonPropertyName("current_bid")] public decimal? CurrentBid { get; set; }
    [JsonPropertyName("bid_count")] public int BidCount { get; set; }
}
