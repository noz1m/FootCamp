using Domain.Entities;
using Infrastructure.Helpers;

namespace Tests.Helpers;

public class DoubleEliminationTests
{
    private static List<string> Players(int count) =>
        Enumerable.Range(1, count).Select(i => $"p{i}").ToList();

    // Играет все матчи до конца. pickWinner решает, кто из двух игроков побеждает.
    private static List<TournamentMatch> PlayOut(List<TournamentMatch> matches, Func<TournamentMatch, string> pickWinner)
    {
        var guard = 0;
        while (matches.Any(m => m.Status == "scheduled"))
        {
            var next = matches.First(m => m.Status == "scheduled");
            next.WinnerId = pickWinner(next);
            next.Status = "completed";
            TournamentHelper.ResolveDoubleElimination(matches);
            Assert.True(++guard < 100, "Bracket never finishes");
        }
        return matches;
    }

    private static string? GrandFinalWinner(List<TournamentMatch> matches) =>
        matches.Single(m => m.Bracket == TournamentHelper.GrandFinal).WinnerId;

    [Theory]
    [InlineData(2, 2)]  // WB1 + GF
    [InlineData(4, 6)]
    [InlineData(8, 14)]
    [InlineData(5, 14)] // сетка на 8
    [InlineData(3, 6)]  // сетка на 4
    public void Generate_CreatesTwoSizeMinusTwoMatches(int players, int expected)
    {
        var matches = TournamentHelper.GenerateDoubleElimination(Guid.NewGuid(), Players(players));

        Assert.Equal(expected, matches.Count);
        Assert.Single(matches, m => m.Bracket == TournamentHelper.GrandFinal);
        // ключ (сетка, раунд, позиция) уникален
        Assert.Equal(matches.Count, matches.Select(m => (m.Bracket, m.Round, m.Position)).Distinct().Count());
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(13)]
    public void PlayOut_AlwaysFinishesWithAWinner(int playerCount)
    {
        var players = Players(playerCount);
        var matches = TournamentHelper.GenerateDoubleElimination(Guid.NewGuid(), players);

        // побеждает игрок с меньшим номером
        PlayOut(matches, m => string.CompareOrdinal(m.Player1Id, m.Player2Id) < 0 ? m.Player1Id! : m.Player2Id!);

        Assert.All(matches, m => Assert.Equal("completed", m.Status));
        Assert.Contains(GrandFinalWinner(matches), players);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(6)]
    public void EveryPlayerExceptChampion_LosesExactlyTwiceOrReachesFinal(int playerCount)
    {
        var players = Players(playerCount);
        var matches = PlayOut(
            TournamentHelper.GenerateDoubleElimination(Guid.NewGuid(), players),
            m => string.CompareOrdinal(m.Player1Id, m.Player2Id) < 0 ? m.Player1Id! : m.Player2Id!);

        var played = matches.Where(m => m.Player1Id != null && m.Player2Id != null).ToList();
        var champion = GrandFinalWinner(matches);

        foreach (var player in players)
        {
            var losses = played.Count(m => (m.Player1Id == player || m.Player2Id == player) && m.WinnerId != player);
            if (player == champion)
                Assert.True(losses <= 1, $"Champion {player} lost {losses} times");
            else
                Assert.InRange(losses, 1, 2);
        }

        // без переигровки гранд-финала: проиграть дважды может только тот, кто не дошёл до финала победителем верхней сетки
        Assert.Equal("p1", champion); // всегда побеждает лучший
    }

    [Fact]
    public void LoserOfWinnersBracket_DropsToLosersBracket()
    {
        var matches = TournamentHelper.GenerateDoubleElimination(Guid.NewGuid(), Players(4));
        var wb1 = matches.Single(m => m.Bracket == TournamentHelper.WinnersBracket && m.Round == 1 && m.Position == 0);
        var loser = wb1.Player2Id;

        wb1.WinnerId = wb1.Player1Id;
        wb1.Status = "completed";
        TournamentHelper.ResolveDoubleElimination(matches);

        var lb1 = matches.Single(m => m.Bracket == TournamentHelper.LosersBracket && m.Round == 1);
        Assert.Equal(loser, lb1.Player1Id);
        Assert.Equal("pending", lb1.Status); // второй соперник ещё не определён
    }

    [Fact]
    public void LosersBracketChampion_CanWinGrandFinal()
    {
        var matches = TournamentHelper.GenerateDoubleElimination(Guid.NewGuid(), Players(4));

        // p1 выигрывает верхнюю сетку, но проигрывает гранд-финал игроку из нижней
        PlayOut(matches, m =>
        {
            if (m.Bracket == TournamentHelper.GrandFinal)
                return m.Player1Id == "p1" ? m.Player2Id! : m.Player1Id!;
            if (m.Player1Id == "p1" || m.Player2Id == "p1")
                return "p1";
            return string.CompareOrdinal(m.Player1Id, m.Player2Id) < 0 ? m.Player1Id! : m.Player2Id!;
        });

        var final = matches.Single(m => m.Bracket == TournamentHelper.GrandFinal);
        Assert.Equal("p1", final.Player1Id);
        Assert.NotEqual("p1", GrandFinalWinner(matches));
    }

    [Fact]
    public void TwoPlayers_GrandFinalIsRematch()
    {
        var matches = TournamentHelper.GenerateDoubleElimination(Guid.NewGuid(), Players(2));
        var wb = matches.Single(m => m.Bracket == TournamentHelper.WinnersBracket);

        wb.WinnerId = wb.Player2Id;
        wb.Status = "completed";
        TournamentHelper.ResolveDoubleElimination(matches);

        var gf = matches.Single(m => m.Bracket == TournamentHelper.GrandFinal);
        Assert.Equal("scheduled", gf.Status);
        Assert.Equal(wb.Player2Id, gf.Player1Id);
        Assert.Equal(wb.Player1Id, gf.Player2Id);
    }

    [Fact]
    public void ByesInFirstRound_DoNotCreateEmptyScheduledMatches()
    {
        var matches = TournamentHelper.GenerateDoubleElimination(Guid.NewGuid(), Players(5));

        Assert.All(matches.Where(m => m.Status == "scheduled"), m =>
        {
            Assert.NotNull(m.Player1Id);
            Assert.NotNull(m.Player2Id);
        });
    }
}
