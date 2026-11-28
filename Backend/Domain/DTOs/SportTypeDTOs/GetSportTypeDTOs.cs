namespace Domain.DTOs.SportTypeDTOs;

public class GetSportTypeDTOs
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Icon { get; set; }
    public bool IsPhysical { get; set; }
    public DateTime CreatedAt { get; set; }
}
