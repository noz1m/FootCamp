namespace Domain.Entities;

public class BookingAmenity
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public Guid AmenityId { get; set; }
    public StadiumAmenity Amenity { get; set; } = null!;
    public decimal Price { get; set; } // цена услуги на момент бронирования
}
