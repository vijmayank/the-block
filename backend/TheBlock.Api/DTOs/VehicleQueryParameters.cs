namespace TheBlock.Api.DTOs;

public class VehicleQueryParameters
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
    public List<string>? Makes { get; set; }
    public List<string>? BodyStyles { get; set; }
    public List<string>? FuelTypes { get; set; }
    public List<string>? Provinces { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public decimal? MinGrade { get; set; }
    public List<string>? TitleStatuses { get; set; }
    public string? Sort { get; set; }
}
