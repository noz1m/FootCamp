using Domain.DTOs.PlayerDTOs;

namespace Infrastructure.Helpers;

// Достижения считаются из статистики игрока «на лету» — отдельная таблица не нужна,
// и бейджи всегда соответствуют актуальным данным
public static class AchievementHelper
{
    private record Definition(string Code, string Title, string Description, int Target, Func<PlayerStatsDTOs, int> Value);

    private static readonly Definition[] Definitions =
    [
        new("first_win", "First Blood", "Win your first match", 1, s => s.Wins),
        new("wins_10", "Veteran", "Win 10 matches", 10, s => s.Wins),
        new("wins_50", "Legend", "Win 50 matches", 50, s => s.Wins),
        new("matches_25", "Regular", "Play 25 matches", 25, s => s.MatchesPlayed),
        new("champion", "Champion", "Win a tournament", 1, s => s.TournamentsWon),
        new("champion_5", "Dynasty", "Win 5 tournaments", 5, s => s.TournamentsWon),
        new("team_player", "Team Player", "Join 10 meetings", 10, s => s.MeetingsJoined),
        new("marathon", "Marathon", "Play 50 hours in computer clubs", 50, s => (int)s.HoursPlayed),
        new("sharpshooter", "Sharpshooter", "Reach an average KDA of 2.0 (in at least 5 matches with KDA)", 200,
            s => s.KdaMatches >= 5 ? (int)Math.Round((s.AverageKda ?? 0) * 100) : 0),
        new("gold_rank", "Golden", "Reach Gold rank (1300 ELO)", 1300, s => s.EloRating),
        new("diamond_rank", "Diamond", "Reach Diamond rank (1700 ELO)", 1700, s => s.EloRating)
    ];

    public static List<AchievementDTOs> Evaluate(PlayerStatsDTOs stats) =>
        Definitions.Select(d =>
        {
            var value = d.Value(stats);
            return new AchievementDTOs
            {
                Code = d.Code,
                Title = d.Title,
                Description = d.Description,
                Target = d.Target,
                Progress = Math.Min(value, d.Target),
                IsEarned = value >= d.Target
            };
        }).ToList();
}
