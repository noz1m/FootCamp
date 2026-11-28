using Domain.Entities;

namespace Domain.DTOs.BookingDTOs;

public class GetBookingDTOs
{
    public Guid Id { get; set; }
    public Guid StadiumId { get; set; }
    public string StadiumName { get; set; } = null!;
    public string UserId { get; set; } = null!;
    public string UserFullName { get; set; } = null!;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal PrepaymentAmount { get; set; }
    public decimal AmenitiesPrice { get; set; }
    public string BookingType { get; set; } = null!;
    public decimal? RefundAmount { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? PaymentStatus { get; set; }
    public List<int> WorkstationNumbers { get; set; } = [];
    public List<string> Amenities { get; set; } = [];
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
