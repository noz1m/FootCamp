namespace Domain.Entities;

public class BookingPC
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public Guid WorkstationId { get; set; }
    public PCWorkstation Workstation { get; set; } = null!;
    public decimal PricePerHour { get; set; } // цена места на момент бронирования
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
