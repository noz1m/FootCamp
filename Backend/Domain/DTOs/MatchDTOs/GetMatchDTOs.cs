using Domain.DTOs.MatchRequestDTOs;

namespace Domain.DTOs.MatchDTOs;

public class GetMatchDTOs
{
    public Guid Id { get; set; }
    public Guid StadiumId { get; set; }
    public string StadiumName { get; set; } = null!;
    public string CreatorId { get; set; } = null!;
    public string CreatorFullName { get; set; } = null!;
    public DateTime MatchTime { get; set; }
    public int MaxPlayers { get; set; }
    public int CurrentPlayers { get; set; }
    public decimal PricePerPlayer { get; set; }
    public string? Description { get; set; }
    public string? StreamUrl { get; set; } // ссылка на трансляцию (Twitch/YouTube)
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public Guid? BookingId { get; set; }
    public string? Title { get; set; }
    public bool IsPublic { get; set; }
    public Guid? SportTypeId { get; set; }
    public string? SportTypeName { get; set; }
    public Guid? GameId { get; set; }
    public string? GameName { get; set; }
    public string? TournamentFormat { get; set; }
    public string? SkillLevel { get; set; }
    public List<GetMatchRequestDTOs> Participants { get; set; } = [];
}
