using Domain.Entities;

namespace Infrastructure.Helpers;

public static class MatchHelper
{
    // Участник встречи: принятое приглашение или одобренный запрос
    public static bool IsActiveParticipant(MatchRequest request)
    {
        return request.Status is "approved" or "accepted";
    }

    // Автоматическое распределение по командам для командных форматов (1v1, 2v2, 5v5).
    // Создатель встречи всегда в команде 1.
    public static int? AssignTeam(Match match, IEnumerable<MatchRequest> requests)
    {
        if (match.TournamentFormat is not ("1v1" or "2v2" or "5v5"))
            return null;

        var participants = requests.Where(IsActiveParticipant).ToList();
        var team1 = 1 + participants.Count(r => r.Team == 1);
        var team2 = participants.Count(r => r.Team == 2);

        return team2 < team1 ? 2 : 1;
    }

    // Увеличивает количество игроков и закрывает набор, если встреча заполнена
    public static void AddPlayer(Match match)
    {
        match.CurrentPlayers++;
        if (match.CurrentPlayers >= match.MaxPlayers)
            match.Status = "full";
    }

    public static void RemovePlayer(Match match)
    {
        if (match.CurrentPlayers > 1)
            match.CurrentPlayers--;

        if (match.Status == "full" && match.CurrentPlayers < match.MaxPlayers)
            match.Status = "open";
    }
}
