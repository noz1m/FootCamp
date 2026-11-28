using Domain.DTOs.StadiumAmenityDTOs;
using Domain.DTOs.StadiumScheduleDTOs;

namespace Domain.DTOs.StadiumDTOs;

public class GetStadiumDTOs
{
     public Guid Id { get; set; }
    public string OwnerId { get; set; } = null!;
    public string OwnerFullName { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string Address { get; set; } = null!;
    public string City { get; set; } = null!;
    public decimal PricePerHour { get; set; }
    public int Capacity { get; set; }
    public string? Facilities { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public bool IsActive { get; set; }
    public bool IsApproved { get; set; }
    public string? ModerationComment { get; set; }
    public Guid? SportTypeId { get; set; }
    public string? SportTypeName { get; set; }
    public string VenueType { get; set; } = null!;
    public decimal? FullVenuePricePerHour { get; set; }
    public int DiscountPercentage { get; set; }
    public int FreeCancellationHours { get; set; }
    public int RefundPercentage { get; set; }
    public double? DistanceKm { get; set; } // заполняется при поиске по координатам
    public double AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public List<string> PhotoUrls { get; set; } = [];
    public List<GetStadiumAmenityDTOs> Amenities { get; set; } = [];
    public List<GetStadiumScheduleDTOs> Schedules { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}
