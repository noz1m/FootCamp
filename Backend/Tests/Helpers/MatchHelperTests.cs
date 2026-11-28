using Domain.Entities;
using Infrastructure.Helpers;

namespace Tests.Helpers;

public class MatchHelperTests
{
    private static MatchRequest Participant(int? team, string status = "accepted") => new()
    {
        Id = Guid.NewGuid(),
        UserId = Guid.NewGuid().ToString(),
        Status = status,
        Team = team
    };

    [Theory]
    [InlineData("approved", true)]
    [InlineData("accepted", true)]
    [InlineData("pending", false)]
    [InlineData("invited", false)]
    [InlineData("rejected", false)]
    [InlineData("declined", false)]
    public void IsActiveParticipant_OnlyApprovedOrAccepted(string status, bool expected)
    {
        Assert.Equal(expected, MatchHelper.IsActiveParticipant(Participant(null, status)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("casual")]
    [InlineData("tournament")]
    public void AssignTeam_NonTeamFormat_ReturnsNull(string? format)
    {
        var match = new Match { TournamentFormat = format, Status = "open" };

        Assert.Null(MatchHelper.AssignTeam(match, []));
    }

    [Fact]
    public void AssignTeam_FirstPlayerGoesToTeam2_BecauseCreatorIsInTeam1()
    {
        var match = new Match { TournamentFormat = "5v5", Status = "open" };

        Assert.Equal(2, MatchHelper.AssignTeam(match, []));
    }

    [Fact]
    public void AssignTeam_BalancesTeams()
    {
        var match = new Match { TournamentFormat = "2v2", Status = "open" };

        // создатель (команда 1) + 1 игрок в команде 2 → поровну, следующий в команду 1
        Assert.Equal(1, MatchHelper.AssignTeam(match, [Participant(2)]));

        // 2 в команде 1 (с создателем) против 1 → следующий в команду 2
        Assert.Equal(2, MatchHelper.AssignTeam(match, [Participant(2), Participant(1)]));
    }

    [Fact]
    public void AssignTeam_IgnoresInactiveRequests()
    {
        var match = new Match { TournamentFormat = "2v2", Status = "open" };

        var result = MatchHelper.AssignTeam(match, [Participant(2, "pending"), Participant(2, "declined")]);

        Assert.Equal(2, result);
    }

    [Fact]
    public void AddPlayer_ClosesMatchWhenFull()
    {
        var match = new Match { MaxPlayers = 2, CurrentPlayers = 1, Status = "open" };

        MatchHelper.AddPlayer(match);

        Assert.Equal(2, match.CurrentPlayers);
        Assert.Equal("full", match.Status);
    }

    [Fact]
    public void AddPlayer_KeepsOpenWhenNotFull()
    {
        var match = new Match { MaxPlayers = 10, CurrentPlayers = 1, Status = "open" };

        MatchHelper.AddPlayer(match);

        Assert.Equal("open", match.Status);
    }

    [Fact]
    public void RemovePlayer_ReopensFullMatch()
    {
        var match = new Match { MaxPlayers = 2, CurrentPlayers = 2, Status = "full" };

        MatchHelper.RemovePlayer(match);

        Assert.Equal(1, match.CurrentPlayers);
        Assert.Equal("open", match.Status);
    }

    [Fact]
    public void RemovePlayer_NeverRemovesCreator()
    {
        var match = new Match { MaxPlayers = 10, CurrentPlayers = 1, Status = "open" };

        MatchHelper.RemovePlayer(match);

        Assert.Equal(1, match.CurrentPlayers);
    }
}
