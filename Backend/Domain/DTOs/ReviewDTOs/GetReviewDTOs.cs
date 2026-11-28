using Domain.Entities;

namespace Domain.DTOs.ReviewDTOs;

public class GetReviewDTOs
{
    public Guid Id { get; set; }
    public Guid StadiumId { get; set; }
    public string StadiumName { get; set; } = null!;
    public string UserId { get; set; } = null!;
    public string UserFullName { get; set; } = null!;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public Guid? BookingId { get; set; }
    public int? PcQualityRating { get; set; }
    public int? AtmosphereRating { get; set; }
    public string? OwnerResponse { get; set; }
    public DateTime? OwnerRespondedAt { get; set; }
    public List<string> PhotoUrls { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}