using Domain.DTOs.TournamentDTOs;
using Domain.Entities;

namespace Infrastructure.Helpers;

public static class TournamentHelper
{
    public const string WinnersBracket = "winners";
    public const string LosersBracket = "losers";
    public const string GrandFinal = "grand_final";

    // ===== Double Elimination =====
    // Верхняя сетка (winners) — как single elimination. Проигравшие падают в нижнюю сетку (losers),
    // второе поражение — вылет. Победители обеих сеток встречаются в гранд-финале.
    // Для сетки на S = 2^k игроков нижняя сетка имеет 2(k-1) раундов:
    //   LB1         — проигравшие WB1 играют между собой;
    //   LB2j (чёт.) — победитель LB(2j-1) против проигравшего WB(j+1);
    //   LB2j+1      — победители LB2j играют между собой.
    // Итого матчей: 2S - 2 (без «переигровки» гранд-финала).
    public static List<TournamentMatch> GenerateDoubleElimination(Guid tournamentId, List<string> players)
    {
        // Верхняя сетка и посев первого раунда — как в single elimination, но без автопродвижения
        var size = 1;
        while (size < players.Count) size *= 2;
        var k = (int)Math.Log2(size);

        var matches = new List<TournamentMatch>();
        void Add(string bracket, int round, int count)
        {
            for (var p = 0; p < count; p++)
                matches.Add(new TournamentMatch
                {
                    Id = Guid.NewGuid(),
                    TournamentId = tournamentId,
                    Bracket = bracket,
                    Round = round,
                    Position = p,
                    Status = "pending"
                });
        }

        for (var r = 1; r <= k; r++)
            Add(WinnersBracket, r, size >> r);

        for (var r = 1; r <= 2 * (k - 1); r++)
            Add(LosersBracket, r, r % 2 == 0 ? size >> (r / 2 + 1) : size >> ((r + 1) / 2 + 1));

        Add(GrandFinal, 1, 1);

        var firstRound = matches.Where(m => m.Bracket == WinnersBracket && m.Round == 1).OrderBy(m => m.Position).ToList();
        var half = size / 2;
        for (var i = 0; i < players.Count; i++)
        {
            var match = firstRound[i % half];
            if (i < half) match.Player1Id = players[i];
            else match.Player2Id = players[i];
        }

        foreach (var match in firstRound)
            ResolveIfReady(match, match.Player1Id, match.Player2Id);

        ResolveDoubleElimination(matches);
        return matches;
    }

    // Откуда берутся игроки матча: (сетка, раунд, позиция, берём победителя или проигравшего)
    private readonly record struct Source(string Bracket, int Round, int Position, bool Winner);

    private static (Source First, Source Second)? GetSources(TournamentMatch m, int k)
    {
        switch (m.Bracket)
        {
            case WinnersBracket when m.Round > 1:
                return (new Source(WinnersBracket, m.Round - 1, 2 * m.Position, true),
                        new Source(WinnersBracket, m.Round - 1, 2 * m.Position + 1, true));

            case LosersBracket when m.Round == 1:
                return (new Source(WinnersBracket, 1, 2 * m.Position, false),
                        new Source(WinnersBracket, 1, 2 * m.Position + 1, false));

            case LosersBracket when m.Round % 2 == 0:
                return (new Source(LosersBracket, m.Round - 1, m.Position, true),
                        new Source(WinnersBracket, m.Round / 2 + 1, m.Position, false));

            case LosersBracket:
                return (new Source(LosersBracket, m.Round - 1, 2 * m.Position, true),
                        new Source(LosersBracket, m.Round - 1, 2 * m.Position + 1, true));

            case GrandFinal:
                // При 2 игроках нижней сетки нет — во втором слоте проигравший единственного матча
                return k == 1
                    ? (new Source(WinnersBracket, 1, 0, true), new Source(WinnersBracket, 1, 0, false))
                    : (new Source(WinnersBracket, k, 0, true), new Source(LosersBracket, 2 * (k - 1), 0, true));

            default:
                return null; // первый раунд верхней сетки — игроки посеяны напрямую
        }
    }

    private static string? LoserOf(TournamentMatch m) =>
        m.WinnerId == null ? null : m.WinnerId == m.Player1Id ? m.Player2Id : m.Player1Id;

    // Матч с двумя игроками ждёт счёта; с одним — игрок проходит дальше (bye); без игроков — пустой слот
    private static void ResolveIfReady(TournamentMatch match, string? player1, string? player2)
    {
        match.Player1Id = player1;
        match.Player2Id = player2;

        if (player1 != null && player2 != null)
        {
            match.Status = "scheduled";
            return;
        }

        match.Status = "completed";
        match.WinnerId = player1 ?? player2;
        match.PlayedAt = DateTime.UtcNow;
    }

    // Заполняет все матчи, у которых определились оба источника. Вызывать после каждого записанного счёта.
    public static void ResolveDoubleElimination(List<TournamentMatch> matches)
    {
        var k = matches.Where(m => m.Bracket == WinnersBracket).Select(m => m.Round).DefaultIfEmpty(1).Max();
        var lookup = matches.ToDictionary(m => (m.Bracket, m.Round, m.Position));

        bool changed;
        do
        {
            changed = false;
            foreach (var match in matches.Where(m => m.Status == "pending"))
            {
                if (GetSources(match, k) is not var (first, second))
                    continue;

                var a = lookup[(first.Bracket, first.Round, first.Position)];
                var b = lookup[(second.Bracket, second.Round, second.Position)];

                string? From(TournamentMatch source, bool winner) =>
                    source.Status != "completed" ? null : winner ? source.WinnerId : LoserOf(source);

                var player1 = From(a, first.Winner);
                var player2 = From(b, second.Winner);

                if (a.Status != "completed" || b.Status != "completed")
                {
                    // Уже известного соперника показываем в сетке сразу, матч ждёт второго
                    match.Player1Id = player1;
                    match.Player2Id = player2;
                    continue;
                }

                ResolveIfReady(match, player1, player2);
                changed = true;
            }
        } while (changed);
    }

    // Single Elimination: сетка на ближайшую степень двойки, игроки без пары проходят дальше автоматически (bye)
    public static List<TournamentMatch> GenerateSingleElimination(Guid tournamentId, List<string> players)
    {
        var size = 1;
        while (size < players.Count) size *= 2;
        var rounds = (int)Math.Log2(size);

        var matches = new List<TournamentMatch>();
        for (var round = 1; round <= rounds; round++)
        for (var position = 0; position < size >> round; position++)
            matches.Add(new TournamentMatch
            {
                Id = Guid.NewGuid(),
                TournamentId = tournamentId,
                Round = round,
                Position = position,
                Status = "pending"
            });

        // Сначала заполняем первый слот каждой пары, затем второй — так в каждой паре есть хотя бы один игрок
        var firstRound = matches.Where(m => m.Round == 1).OrderBy(m => m.Position).ToList();
        var half = size / 2;
        for (var i = 0; i < players.Count; i++)
        {
            var match = firstRound[i % half];
            if (i < half) match.Player1Id = players[i];
            else match.Player2Id = players[i];
        }

        foreach (var match in firstRound)
        {
            if (match.Player1Id != null && match.Player2Id != null)
            {
                match.Status = "scheduled";
                continue;
            }

            match.Status = "completed";
            match.WinnerId = match.Player1Id ?? match.Player2Id;
            match.PlayedAt = DateTime.UtcNow;
            AdvanceWinner(matches, match);
        }

        return matches;
    }

    // Round Robin: каждый с каждым, раунды по круговому методу
    public static List<TournamentMatch> GenerateRoundRobin(Guid tournamentId, List<string> players)
    {
        var list = players.Cast<string?>().ToList();
        if (list.Count % 2 == 1) list.Add(null);

        var count = list.Count;
        var matches = new List<TournamentMatch>();

        for (var round = 0; round < count - 1; round++)
        {
            for (var i = 0; i < count / 2; i++)
            {
                var home = list[i];
                var away = list[count - 1 - i];
                if (home == null || away == null) continue;

                matches.Add(new TournamentMatch
                {
                    Id = Guid.NewGuid(),
                    TournamentId = tournamentId,
                    Round = round + 1,
                    Position = i,
                    Player1Id = home,
                    Player2Id = away,
                    Status = "scheduled"
                });
            }

            // первый игрок фиксирован, остальные сдвигаются по кругу
            var last = list[count - 1];
            list.RemoveAt(count - 1);
            list.Insert(1, last);
        }

        return matches;
    }

    public static void AdvanceWinner(List<TournamentMatch> matches, TournamentMatch completed)
    {
        var next = matches.FirstOrDefault(m => m.Round == completed.Round + 1 && m.Position == completed.Position / 2);
        if (next == null) return;

        if (completed.Position % 2 == 0) next.Player1Id = completed.WinnerId;
        else next.Player2Id = completed.WinnerId;

        if (next.Player1Id != null && next.Player2Id != null)
            next.Status = "scheduled";
    }

    // Таблица лидеров по сыгранным матчам (bye не учитываются)
    public static List<LeaderboardEntryDTOs> BuildLeaderboard(IEnumerable<TournamentMatch> matches)
    {
        var played = matches
            .Where(m => m.Status == "completed" && m.Player1Id != null && m.Player2Id != null)
            .ToList();

        var players = new Dictionary<string, (string FullName, string? Avatar, int Played, int Wins, int Losses, int ScoreDiff)>();

        void Add(string id, ApplicationUser? user, bool? won, int scoreDiff)
        {
            players.TryGetValue(id, out var entry);
            entry.FullName = user?.FullName ?? entry.FullName ?? string.Empty;
            entry.Avatar = user?.AvatarUrl ?? entry.Avatar;
            entry.Played++;
            if (won == true) entry.Wins++;
            if (won == false) entry.Losses++;
            entry.ScoreDiff += scoreDiff;
            players[id] = entry;
        }

        foreach (var m in played)
        {
            var diff = (m.Score1 ?? 0) - (m.Score2 ?? 0);
            Add(m.Player1Id!, m.Player1, m.WinnerId == null ? null : m.WinnerId == m.Player1Id, diff);
            Add(m.Player2Id!, m.Player2, m.WinnerId == null ? null : m.WinnerId == m.Player2Id, -diff);
        }

        var rank = 0;
        return players
            .OrderByDescending(p => p.Value.Wins)
            .ThenByDescending(p => p.Value.ScoreDiff)
            .ThenBy(p => p.Value.Losses)
            .Select(p => new LeaderboardEntryDTOs
            {
                Rank = ++rank,
                UserId = p.Key,
                FullName = p.Value.FullName,
                AvatarUrl = p.Value.Avatar,
                MatchesPlayed = p.Value.Played,
                Wins = p.Value.Wins,
                Losses = p.Value.Losses,
                WinRate = p.Value.Wins + p.Value.Losses == 0
                    ? 0
                    : Math.Round(100.0 * p.Value.Wins / (p.Value.Wins + p.Value.Losses), 1)
            })
            .ToList();
    }
}
