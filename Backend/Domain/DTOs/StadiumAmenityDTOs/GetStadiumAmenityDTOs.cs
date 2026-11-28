namespace Domain.DTOs.StadiumAmenityDTOs;

public class GetStadiumAmenityDTOs
{
    public Guid Id { get; set; }
    public Guid StadiumId { get; set; }
    public string AmenityType { get; set; } = null!;
    public string? Description { get; set; }
    public decimal AdditionalPrice { get; set; }
}
