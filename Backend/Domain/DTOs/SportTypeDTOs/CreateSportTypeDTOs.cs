using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.SportTypeDTOs;

public class CreateSportTypeDTOs
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 50 characters.")]
    public string Name { get; set; } = null!;

    [StringLength(500, ErrorMessage = "Icon URL cannot exceed 500 characters.")]
    public string? Icon { get; set; }

    public bool IsPhysical { get; set; } = true;
}
