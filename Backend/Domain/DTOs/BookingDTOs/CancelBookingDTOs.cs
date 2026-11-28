using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.BookingDTOs;

public class CancelBookingDTOs
{
    [StringLength(500, ErrorMessage = "Reason cannot exceed 500 characters.")]
    public string? Reason { get; set; }
}
