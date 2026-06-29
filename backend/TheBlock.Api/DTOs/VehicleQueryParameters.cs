namespace TheBlock.Api.DTOs;

public class VehicleQueryParameters
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
    public string? Make { get; set; }
    public string? BodyStyle { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public decimal? MinGrade { get; set; }
    public string? TitleStatus { get; set; }
    public string? Sort { get; set; }
}
