namespace Domain.Entities;

public class StadiumAmenity
{
    public Guid Id { get; set; }
    public Guid StadiumId { get; set; }
    public Stadium Stadium { get; set; } = null!;
    public string AmenityType { get; set; } = null!; // parking, shower, locker_room, equipment_rental, drinks_food, premium_headset, tournaments, big_screen
    public string? Description { get; set; }
    public decimal AdditionalPrice { get; set; } // 0 — бесплатно
}
