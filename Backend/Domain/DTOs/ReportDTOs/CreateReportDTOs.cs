using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.ReportDTOs;

public class CreateReportDTOs
{
    [Required(ErrorMessage = "Entity type is required.")]
    [RegularExpression("^(review|stadium|user)$", ErrorMessage = "Entity type must be: review, stadium or user.")]
    public string EntityType { get; set; } = null!;

    [Required(ErrorMessage = "Entity ID is required.")]
    public string EntityId { get; set; } = null!;

    [Required(ErrorMessage = "Reason is required.")]
    [RegularExpression("^(spam|fake|abuse|inappropriate|other)$", ErrorMessage = "Reason must be: spam, fake, abuse, inappropriate or other.")]
    public string Reason { get; set; } = null!;

    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string? Description { get; set; }
}
