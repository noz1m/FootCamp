using Domain.Entities;
using Infrastructure.Helpers;

namespace Tests.Helpers;

public class TournamentHelperTests
{
    private static readonly Guid TournamentId = Guid.NewGuid();

    private static List<string> Players(int count) =>
        Enumerable.Range(1, count).Select(i => $"p{i}").ToList();

    [Fact]
    public void SingleElimination_FourPlayers_CreatesTwoRoundsWithoutByes()
    {
        var matches = TournamentHelper.GenerateSingleElimination(TournamentId, Players(4));

        Assert.Equal(3, matches.Count);
        var firstRound = matches.Where(m => m.Round == 1).ToList();
        Assert.Equal(2, firstRound.Count);
        Assert.All(firstRound, m =>
        {
            Assert.NotNull(m.Player1Id);
            Assert.NotNull(m.Player2Id);
            Assert.Equal("scheduled", m.Status);
        });

        var final = Assert.Single(matches, m => m.Round == 2);
        Assert.Equal("pending", final.Status);
        Assert.All(matches, m => Assert.Equal(TournamentId, m.TournamentId));
    }

    [Fact]
    public void SingleElimination_AllPlayersAppearExactlyOnceInFirstRound()
    {
        var players = Players(6);

        var firstRound = TournamentHelper.GenerateSingleElimination(TournamentId, players)
            .Where(m => m.Round == 1)
            .SelectMany(m => new[] { m.Player1Id, m.Player2Id })
            .Where(p => p != null)
            .ToList();

        Assert.Equal(players.OrderBy(p => p), firstRound.OrderBy(p => p));
    }

    [Fact]
    public void SingleElimination_FivePlayers_GivesByesAndAdvancesThem()
    {
        var matches = TournamentHelper.GenerateSingleElimination(TournamentId, Players(5));

        // сетка на 8: 4 + 2 + 1 матчей
        Assert.Equal(7, matches.Count);

        var firstRound = matches.Where(m => m.Round == 1).ToList();
        var byes = firstRound.Where(m => m.Player2Id == null).ToList();
        Assert.Equal(3, byes.Count);
        Assert.All(byes, m =>
        {
            Assert.Equal("completed", m.Status);
            Assert.Equal(m.Player1Id, m.WinnerId);
        });

        // каждый победитель bye должен оказаться во втором раунде
        var secondRoundPlayers = matches.Where(m => m.Round == 2)
            .SelectMany(m => new[] { m.Player1Id, m.Player2Id })
            .ToList();
        Assert.All(byes, m => Assert.Contains(m.WinnerId, secondRoundPlayers));

        // ни одного матча, где не хватает обоих игроков, в первом раунде нет
        Assert.DoesNotContain(firstRound, m => m.Player1Id == null && m.Player2Id == null);
    }

    [Fact]
    public void AdvanceWinner_FillsCorrectSlotAndSchedulesNextMatch()
    {
        var matches = TournamentHelper.GenerateSingleElimination(TournamentId, Players(4));
        var semi0 = matches.Single(m => m.Round == 1 && m.Position == 0);
        var semi1 = matches.Single(m => m.Round == 1 && m.Position == 1);
        var final = matches.Single(m => m.Round == 2);

        semi0.WinnerId = semi0.Player1Id;
        TournamentHelper.AdvanceWinner(matches, semi0);
        Assert.Equal(semi0.Player1Id, final.Player1Id);
        Assert.Equal("pending", final.Status);

        semi1.WinnerId = semi1.Player2Id;
        TournamentHelper.AdvanceWinner(matches, semi1);
        Assert.Equal(semi1.Player2Id, final.Player2Id);
        Assert.Equal("scheduled", final.Status);
    }

    [Fact]
    public void AdvanceWinner_FinalHasNoNextMatch_DoesNothing()
    {
        var matches = TournamentHelper.GenerateSingleElimination(TournamentId, Players(2));
        var final = Assert.Single(matches);
        final.WinnerId = final.Player1Id;

        var exception = Record.Exception(() => TournamentHelper.AdvanceWinner(matches, final));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(4, 6, 3)]
    [InlineData(5, 10, 5)] // нечётное число — каждый раунд кто-то отдыхает
    [InlineData(2, 1, 1)]
    public void RoundRobin_EveryoneMeetsEveryoneOnce(int playerCount, int expectedMatches, int expectedRounds)
    {
        var players = Players(playerCount);

        var matches = TournamentHelper.GenerateRoundRobin(TournamentId, players);

        Assert.Equal(expectedMatches, matches.Count);
        Assert.Equal(expectedRounds, matches.Select(m => m.Round).Distinct().Count());

        var pairs = matches
            .Select(m => string.Join("|", new[] { m.Player1Id, m.Player2Id }.OrderBy(p => p)))
            .ToList();
        Assert.Equal(pairs.Count, pairs.Distinct().Count());

        // в одном раунде игрок играет не больше одного раза
        foreach (var round in matches.GroupBy(m => m.Round))
        {
            var inRound = round.SelectMany(m => new[] { m.Player1Id, m.Player2Id }).ToList();
            Assert.Equal(inRound.Count, inRound.Distinct().Count());
        }
    }

    [Fact]
    public void BuildLeaderboard_RanksByWinsThenScoreDiff_AndIgnoresByes()
    {
        var a = new ApplicationUser { Id = "a", FullName = "Alice" };
        var b = new ApplicationUser { Id = "b", FullName = "Bob" };
        var c = new ApplicationUser { Id = "c", FullName = "Carl" };

        TournamentMatch Played(ApplicationUser p1, ApplicationUser p2, int s1, int s2) => new()
        {
            Id = Guid.NewGuid(),
            Player1Id = p1.Id, Player1 = p1,
            Player2Id = p2.Id, Player2 = p2,
            Score1 = s1, Score2 = s2,
            WinnerId = s1 > s2 ? p1.Id : p2.Id,
            Status = "completed"
        };

        var matches = new List<TournamentMatch>
        {
            Played(a, b, 3, 0),
            Played(b, c, 2, 1),
            Played(c, a, 5, 4),
            // bye — не должен учитываться
            new() { Id = Guid.NewGuid(), Player1Id = "a", WinnerId = "a", Status = "completed" },
            // не сыгран — не учитывается
            new() { Id = Guid.NewGuid(), Player1Id = "a", Player2Id = "b", Status = "scheduled" }
        };

        var board = TournamentHelper.BuildLeaderboard(matches);

        Assert.Equal(3, board.Count);
        // у всех по 1 победе; разница счёта: a = +3-1 = +2, c = -1+1 = 0, b = -3+1 = -2
        Assert.Equal(["a", "c", "b"], board.Select(e => e.UserId));
        Assert.Equal([1, 2, 3], board.Select(e => e.Rank));

        var alice = board[0];
        Assert.Equal("Alice", alice.FullName);
        Assert.Equal(2, alice.MatchesPlayed);
        Assert.Equal(1, alice.Wins);
        Assert.Equal(1, alice.Losses);
        Assert.Equal(50.0, alice.WinRate);
    }

    [Fact]
    public void BuildLeaderboard_NoCompletedMatches_IsEmpty()
    {
        Assert.Empty(TournamentHelper.BuildLeaderboard([]));
    }
}
