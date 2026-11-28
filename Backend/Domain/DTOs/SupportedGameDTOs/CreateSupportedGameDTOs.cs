using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.SupportedGameDTOs;

public class CreateSupportedGameDTOs
{
    [Required(ErrorMessage = "Game name is required.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Game name must be between 1 and 100 characters.")]
    public string GameName { get; set; } = null!;

    [StringLength(500, ErrorMessage = "Game icon URL cannot exceed 500 characters.")]
    public string? GameIcon { get; set; }

    public bool IsInstalled { get; set; } = true;
}
