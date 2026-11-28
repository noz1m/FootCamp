using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.ReviewDTOs;

public class OwnerResponseDTOs
{
    [Required(ErrorMessage = "Response is required.")]
    [StringLength(1000, MinimumLength = 1, ErrorMessage = "Response must be between 1 and 1000 characters.")]
    public string Response { get; set; } = null!;
}
