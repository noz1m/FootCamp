namespace Domain.DTOs.WorkstationDTOs;

public class ClubLayoutDTOs
{
    public Guid ClubId { get; set; }
    public string ClubName { get; set; } = null!;
    public int TotalPCs { get; set; }
    public int Width { get; set; }  // максимальный X + 1
    public int Height { get; set; } // максимальный Y + 1
    public List<WorkstationAvailabilityDTOs> Workstations { get; set; } = [];
}
