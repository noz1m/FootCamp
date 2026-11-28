using Domain.DTOs.StadiumAmenityDTOs;
using Domain.DTOs.StadiumScheduleDTOs;
using Domain.DTOs.SupportedGameDTOs;

namespace Domain.DTOs.ComputerClubDTOs;

public class GetComputerClubDTOs
{
    public Guid Id { get; set; }
    public string OwnerId { get; set; } = null!;
    public string OwnerFullName { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string Address { get; set; } = null!;
    public string City { get; set; } = null!;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public decimal PricePerHour { get; set; }
    public decimal? FullVenuePricePerHour { get; set; }
    public int DiscountPercentage { get; set; }
    public int FreeCancellationHours { get; set; }
    public int RefundPercentage { get; set; }
    public int TotalPCs { get; set; }
    public int AvailablePCs { get; set; }
    public bool VIPZoneAvailable { get; set; }
    public bool ConsoleZoneAvailable { get; set; }
    public bool IsActive { get; set; }
    public bool IsApproved { get; set; }
    public double AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public List<string> PhotoUrls { get; set; } = [];
    public List<GetSupportedGameDTOs> Games { get; set; } = [];
    public List<GetStadiumAmenityDTOs> Amenities { get; set; } = [];
    public List<GetStadiumScheduleDTOs> Schedules { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}
