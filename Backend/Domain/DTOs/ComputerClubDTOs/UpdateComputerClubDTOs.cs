namespace Domain.DTOs.ComputerClubDTOs;

public class UpdateComputerClubDTOs
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public decimal? PricePerHour { get; set; }
    public decimal? FullVenuePricePerHour { get; set; }
    public int? TotalPCs { get; set; }
    public bool? VIPZoneAvailable { get; set; }
    public bool? ConsoleZoneAvailable { get; set; }
    public int? DiscountPercentage { get; set; }
    public int? FreeCancellationHours { get; set; }
    public int? RefundPercentage { get; set; }
    public bool? IsActive { get; set; }
}
