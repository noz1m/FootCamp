using Domain.DTOs.TournamentDTOs;
using Domain.Entities;
using Infrastructure.Helpers;
using Infrastructure.Matches.Interfaces;
using Infrastructure.PlayerRatings.Interfaces;
using Infrastructure.Tournaments.Interfaces;
using Infrastructure.Tournaments.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Match = Domain.Entities.Match;
using Tests.TestSupport;

namespace Tests.Services;

public class TournamentServiceTests
{
    private const string Organizer = "org";

    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly Mock<IMatchRepository> matches = new();
    private readonly Mock<IPlayerRatingService> ratings = new();

    private readonly Match meeting;
    private Tournament? saved;

    public TournamentServiceTests()
    {
        meeting = new Match
        {
            Id = Guid.NewGuid(),
            CreatorId = Organizer,
            Status = "open",
            MaxPlayers = 8,
            Game = new SupportedGame { Id = Guid.NewGuid(), GameName = "CS2" },
            Requests = new[] { "p2", "p3", "p4" }.Select(u => new MatchRequest
            {
                Id = Guid.NewGuid(), UserId = u, Status = "approved"
            }).ToList()
        };
        matches.Setup(r => r.GetByIdAsync(meeting.Id)).ReturnsAsync(meeting);

        // Репозиторий хранит турнир «в памяти», чтобы сервис работал с одним и тем же объектом
        tournaments.Setup(r => r.CreateAsync(It.IsAny<Tournament>()))
            .Callback<Tournament>(t => saved = t).ReturnsAsync(1);
        tournaments.Setup(r => r.UpdateAsync(It.IsAny<Tournament>()))
            .Callback<Tournament>(t => saved = t).ReturnsAsync(1);
        tournaments.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(() => Restore(saved));
        tournaments.Setup(r => r.GetTournamentMatchByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Guid id) => saved?.Matches.FirstOrDefault(m => m.Id == id));
    }

    // Сервис обнуляет навигационные свойства перед сохранением — как EF, «загружаем» их обратно
    private Tournament? Restore(Tournament? t)
    {
        if (t == null) return null;
        t.Match = meeting;
        return t;
    }

    private TournamentService CreateService(string? userId = Organizer, params string[] roles) => new(
        tournaments.Object, matches.Object, ratings.Object, TestFactory.HttpContextFor(userId, roles),
        NullLogger<TournamentService>.Instance, TestFactory.Mapper);

    private async Task<Tournament> Create(string format)
    {
        var result = await CreateService().CreateTournamentAsync(new CreateTournamentDTOs
        {
            MatchId = meeting.Id, Name = "Cup", Format = format
        });
        Assert.True(result.IsSuccess, result.Message);
        return saved!;
    }

    [Theory]
    [InlineData("single_elimination", 3)]
    [InlineData("double_elimination", 6)]
    [InlineData("round_robin", 6)]
    public async Task Create_GeneratesBracketForFormat(string format, int expectedMatches)
    {
        var tournament = await Create(format);

        Assert.Equal(format, tournament.Format);
        Assert.Equal("in_progress", tournament.Status);
        Assert.Equal(expectedMatches, tournament.Matches.Count);
    }

    [Fact]
    public async Task Create_ByNonOrganizer_IsForbidden()
    {
        var result = await CreateService("p2").CreateTournamentAsync(new CreateTournamentDTOs
        {
            MatchId = meeting.Id, Name = "Cup", Format = "single_elimination"
        });

        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task Create_WithOnePlayer_IsRejected()
    {
        meeting.Requests = [];

        var result = await CreateService().CreateTournamentAsync(new CreateTournamentDTOs
        {
            MatchId = meeting.Id, Name = "Cup", Format = "single_elimination"
        });

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Create_Twice_ReturnsConflict()
    {
        tournaments.Setup(r => r.GetByMatchIdAsync(meeting.Id)).ReturnsAsync(new Tournament { Id = Guid.NewGuid() });

        var result = await CreateService().CreateTournamentAsync(new CreateTournamentDTOs
        {
            MatchId = meeting.Id, Name = "Cup", Format = "round_robin"
        });

        Assert.Equal(409, result.StatusCode);
    }

    private Task<Domain.ApiResponse.Response<GetTournamentDTOs>> Score(Guid matchId, int s1, int s2, RecordScoreDTOs? extra = null, string? user = Organizer)
    {
        var dto = extra ?? new RecordScoreDTOs();
        dto.Score1 = s1;
        dto.Score2 = s2;
        return CreateService(user).RecordScoreAsync(matchId, dto);
    }

    [Fact]
    public async Task RecordScore_StoresKdaAndUpdatesEloWithGame()
    {
        var tournament = await Create("single_elimination");
        var first = tournament.Matches.First(m => m.Status == "scheduled");
        var (p1, p2) = (first.Player1Id!, first.Player2Id!);

        var result = await Score(first.Id, 16, 9, new RecordScoreDTOs
        {
            Player1Kills = 25, Player1Deaths = 10, Player1Assists = 5,
            Player2Kills = 12, Player2Deaths = 20, Player2Assists = 3
        });

        Assert.True(result.IsSuccess, result.Message);
        var stored = saved!.Matches.Single(m => m.Id == first.Id);
        Assert.Equal(p1, stored.WinnerId);
        Assert.Equal(25, stored.Player1Kills);
        Assert.Equal(20, stored.Player2Deaths);
        ratings.Verify(r => r.ApplyMatchResultAsync(p1, p2, p1, "CS2"), Times.Once);
    }

    [Fact]
    public async Task RecordScore_EloFailure_DoesNotLoseScore()
    {
        ratings.Setup(r => r.ApplyMatchResultAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ThrowsAsync(new InvalidOperationException("db down"));
        var tournament = await Create("single_elimination");
        var first = tournament.Matches.First(m => m.Status == "scheduled");

        var result = await Score(first.Id, 2, 0);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("completed", saved!.Matches.Single(m => m.Id == first.Id).Status);
    }

    [Fact]
    public async Task RecordScore_ByNonOrganizer_IsForbidden()
    {
        var tournament = await Create("single_elimination");
        var first = tournament.Matches.First(m => m.Status == "scheduled");

        var result = await Score(first.Id, 1, 0, user: "p2");

        Assert.Equal(403, result.StatusCode);
        ratings.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("single_elimination")]
    [InlineData("double_elimination")]
    public async Task RecordScore_DrawInElimination_IsRejected(string format)
    {
        var tournament = await Create(format);
        var first = tournament.Matches.First(m => m.Status == "scheduled");

        var result = await Score(first.Id, 5, 5);

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task RecordScore_DrawInRoundRobin_IsAllowed()
    {
        var tournament = await Create("round_robin");
        var first = tournament.Matches.First();

        var result = await Score(first.Id, 1, 1);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Null(saved!.Matches.Single(m => m.Id == first.Id).WinnerId);
        ratings.Verify(r => r.ApplyMatchResultAsync(first.Player1Id!, first.Player2Id!, null, "CS2"), Times.Once);
    }

    [Fact]
    public async Task RecordScore_SameMatchTwice_IsRejected()
    {
        var tournament = await Create("single_elimination");
        var first = tournament.Matches.First(m => m.Status == "scheduled");
        await Score(first.Id, 1, 0);

        var result = await Score(first.Id, 1, 0);

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task DoubleElimination_FullTournament_CompletesWithGrandFinalWinner()
    {
        await Create("double_elimination");

        // Играем до конца: всегда побеждает первый игрок матча
        for (var i = 0; i < 20 && saved!.Status != "completed"; i++)
        {
            var next = saved.Matches.First(m => m.Status == "scheduled");
            var result = await Score(next.Id, 2, 1);
            Assert.True(result.IsSuccess, result.Message);
        }

        Assert.Equal("completed", saved!.Status);
        var grandFinal = saved.Matches.Single(m => m.Bracket == TournamentHelper.GrandFinal);
        Assert.NotNull(grandFinal.WinnerId);
        Assert.Equal(grandFinal.WinnerId, saved.WinnerId);
        // 4 игрока → 6 матчей, все сыграны (без bye) → 6 пересчётов ELO
        ratings.Verify(r => r.ApplyMatchResultAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), "CS2"), Times.Exactly(6));
    }

    [Fact]
    public async Task RecordScore_AfterCompletion_IsRejected()
    {
        await Create("single_elimination");
        while (saved!.Status != "completed")
            await Score(saved.Matches.First(m => m.Status == "scheduled").Id, 1, 0);

        var any = saved.Matches.First();
        var result = await Score(any.Id, 1, 0);

        Assert.Equal(400, result.StatusCode);
    }
}
