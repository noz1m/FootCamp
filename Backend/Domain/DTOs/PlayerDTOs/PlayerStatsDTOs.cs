namespace Domain.DTOs.PlayerDTOs;

public class PlayerStatsDTOs
{
    public string UserId { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? AvatarUrl { get; set; }
    public int MatchesPlayed { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public double WinRate { get; set; } // процент побед
    public int TournamentsWon { get; set; }
    public int MeetingsJoined { get; set; }
    public double HoursPlayed { get; set; } // часы по завершённым бронированиям
    public double? AverageKda { get; set; } // средний KDA по матчам, где он записан (null — нет данных)
    public int KdaMatches { get; set; }     // сколько матчей учтено в KDA
    public int EloRating { get; set; }      // общий ELO-рейтинг
    public string Rank { get; set; } = null!; // Bronze, Silver, Gold, Platinum, Diamond
    public List<FavoriteGameDTOs> FavoriteGames { get; set; } = [];
}

public class FavoriteGameDTOs
{
    public string GameName { get; set; } = null!;
    public int TimesPlayed { get; set; }
}
