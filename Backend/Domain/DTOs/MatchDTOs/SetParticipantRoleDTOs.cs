using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.MatchDTOs;

public class SetParticipantRoleDTOs
{
    [StringLength(50, ErrorMessage = "Role cannot exceed 50 characters.")]
    public string? Role { get; set; } // Captain, Support, Sniper, Entry ...

    [Range(1, 2, ErrorMessage = "Team must be 1 or 2.")]
    public int? Team { get; set; }
}
