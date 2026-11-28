using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.TournamentDTOs;

public class CreateTournamentDTOs
{
    [Required(ErrorMessage = "Match ID is required.")]
    public Guid MatchId { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters.")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Format is required.")]
    [RegularExpression("^(single_elimination|double_elimination|round_robin)$",
        ErrorMessage = "Format must be: single_elimination, double_elimination or round_robin.")]
    public string Format { get; set; } = null!;
}
