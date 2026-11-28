namespace Domain.DTOs.FavoriteDTOs;

public class GetFavoriteDTOs
{
    public Guid StadiumId { get; set; }
    public string StadiumName { get; set; } = null!;
    public string Address { get; set; } = null!;
    public string VenueType { get; set; } = null!;
    public decimal PricePerHour { get; set; }
    public string? PhotoUrl { get; set; }
    public DateTime CreatedAt { get; set; }
}
