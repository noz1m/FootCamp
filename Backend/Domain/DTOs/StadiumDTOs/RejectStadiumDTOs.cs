using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.StadiumDTOs;

public class RejectStadiumDTOs
{
    [StringLength(500, ErrorMessage = "Reason cannot exceed 500 characters.")]
    public string? Reason { get; set; }
}
