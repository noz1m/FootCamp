using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.StadiumAmenityDTOs;

public class CreateStadiumAmenityDTOs
{
    [Required(ErrorMessage = "Amenity type is required.")]
    [RegularExpression("^(parking|shower|locker_room|equipment_rental|drinks_food|premium_headset|tournaments|big_screen|other)$",
        ErrorMessage = "Amenity type must be: parking, shower, locker_room, equipment_rental, drinks_food, premium_headset, tournaments, big_screen or other.")]
    public string AmenityType { get; set; } = null!;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string? Description { get; set; }

    [Range(0, 1000000, ErrorMessage = "Additional price must be 0 or greater.")]
    public decimal AdditionalPrice { get; set; }
}
