using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.MatchDTOs;

public class CreateMatchDTOs
{
    [Required(ErrorMessage = "Stadium ID is required.")]
    public Guid StadiumId { get; set; }

    [Required(ErrorMessage = "Match time is required.")]
    public DateTime MatchTime { get; set; }

    [Required(ErrorMessage = "Max players is required.")]
    [Range(2, 100, ErrorMessage = "Max players must be between 2 and 100.")]
    public int MaxPlayers { get; set; }

    [Range(0, 1000000, ErrorMessage = "Price per player must be 0 or greater.")]
    public decimal PricePerPlayer { get; set; }

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string? Description { get; set; }

    // Встреча на основе бронирования — StadiumId и MatchTime берутся из бронирования
    public Guid? BookingId { get; set; }

    [StringLength(100, ErrorMessage = "Title cannot exceed 100 characters.")]
    public string? Title { get; set; }

    public bool IsPublic { get; set; } = true;

    public Guid? SportTypeId { get; set; }

    public Guid? GameId { get; set; } // для киберспорта — игра из списка установленных

    [RegularExpression("^(casual|1v1|2v2|5v5|tournament)$", ErrorMessage = "Format must be: casual, 1v1, 2v2, 5v5 or tournament.")]
    public string? TournamentFormat { get; set; }

    [RegularExpression("^(beginner|intermediate|pro)$", ErrorMessage = "Skill level must be: beginner, intermediate or pro.")]
    public string? SkillLevel { get; set; }
}