namespace Domain.DTOs.SupportedGameDTOs;

public class GetSupportedGameDTOs
{
    public Guid Id { get; set; }
    public Guid ClubId { get; set; }
    public string GameName { get; set; } = null!;
    public string? GameIcon { get; set; }
    public bool IsInstalled { get; set; }
}
