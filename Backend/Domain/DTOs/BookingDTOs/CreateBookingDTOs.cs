using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.BookingDTOs;

public class CreateBookingDTOs
{
    [Required(ErrorMessage = "Stadium ID is required.")]
    public Guid StadiumId { get; set; }

    [Required(ErrorMessage = "Start time is required.")]
    public DateTime StartTime { get; set; }

    [Required(ErrorMessage = "End time is required.")]
    public DateTime EndTime { get; set; }

    [Range(0, 1000000, ErrorMessage = "Prepayment amount must be 0 or greater.")]
    public decimal PrepaymentAmount { get; set; }

    // Для компьютерных клубов: full_venue — весь зал, specific_pcs — конкретные ПК
    [RegularExpression("^(full_venue|specific_pcs)$", ErrorMessage = "Booking type must be: full_venue or specific_pcs.")]
    public string BookingType { get; set; } = "full_venue";

    public List<Guid> WorkstationIds { get; set; } = []; // выбранные ПК (для specific_pcs)

    public List<Guid> AmenityIds { get; set; } = []; // доп. услуги (аренда инвентаря и т.д.)
}