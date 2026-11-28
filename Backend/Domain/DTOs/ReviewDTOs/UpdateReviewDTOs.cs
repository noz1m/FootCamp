namespace Domain.DTOs.ReviewDTOs;

public class UpdateReviewDTOs
{
    public int? Rating { get; set; }      // 1-5
    public string? Comment { get; set; }
    public int? PcQualityRating { get; set; }   // 1-5
    public int? AtmosphereRating { get; set; }  // 1-5
}
