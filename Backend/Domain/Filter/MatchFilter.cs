using Domain.Pagination;

namespace Domain.Filter;

public class MatchFilter : ValidFilter
{
    public int? MinPlayers { get; set; }
    public int? MaxPlayers { get; set; }
    public string? Status { get; set; }    // open, confirmed, cancelled
    public Guid? StadiumId { get; set; }
    public string? CreatorId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public bool? IsPublic { get; set; }
    public string? Game { get; set; }             // название игры
    public string? TournamentFormat { get; set; } // casual, 1v1, 2v2, 5v5, tournament
    public string? SkillLevel { get; set; }       // beginner, intermediate, pro
    public string? VenueType { get; set; }        // stadium, computer_club
    public string? ParticipantId { get; set; }   // создатель или подтверждённый участник ("мои встречи")
    public bool ExcludeCancelled { get; set; }
    public bool SortDescending { get; set; }      // по умолчанию — по времени встречи, ближайшие первыми
}
