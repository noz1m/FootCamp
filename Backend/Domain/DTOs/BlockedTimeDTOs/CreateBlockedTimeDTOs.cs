using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.BlockedTimeDTOs;

public class CreateBlockedTimeDTOs
{
    public Guid? WorkstationId { get; set; } // для блокировки конкретного ПК

    [Required(ErrorMessage = "Start time is required.")]
    public DateTime StartTime { get; set; }

    [Required(ErrorMessage = "End time is required.")]
    public DateTime EndTime { get; set; }

    [StringLength(300, ErrorMessage = "Reason cannot exceed 300 characters.")]
    public string? Reason { get; set; }
}
