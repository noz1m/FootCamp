using Domain.Filter;
using Domain.DTOs.MatchDTOs;
using Domain.Entities;
using Infrastructure.Bookings.Interfaces;
using Infrastructure.MatchRequests.Interfaces;
using Infrastructure.Matches.Interfaces;
using Infrastructure.Matches.Services;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Infrastructure.SupportedGames.Interfaces;
using Infrastructure.Users.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Tests.TestSupport;
using Match = Domain.Entities.Match;

namespace Tests.Services;

public class MatchServiceTests
{
    private const string Organizer = "org";
    private const string Friend = "friend";

    private readonly Mock<IMatchRepository> matches = new();
    private readonly Mock<IMatchRequestRepository> requests = new();
    private readonly Mock<IBookingRepository> bookings = new();
    private readonly Mock<IStadiumRepository> stadiums = new();
    private readonly Mock<ISupportedGameRepository> games = new();
    private readonly Mock<IUserRepository> users = new();
    private readonly Mock<INotificationService> notifications = new();

    private readonly Stadium stadium = new()
    {
        Id = Guid.NewGuid(), OwnerId = "owner", Name = "Arena", Description = "d", Address = "a", City = "c", IsActive = true, IsApproved = true
    };

    private readonly ApplicationUser organizer = new() { Id = Organizer, FullName = "Organizer", IsActive = true };
    private readonly ApplicationUser friend = new() { Id = Friend, FullName = "Friend", Email = "friend@test.uz", UserName = "friend", IsActive = true };

    private readonly Match meeting;
    private Match? createdMatch;
    private MatchRequest? savedRequest;

    public MatchServiceTests()
    {
        meeting = new Match
        {
            Id = Guid.NewGuid(),
            StadiumId = stadium.Id,
            Stadium = stadium,
            CreatorId = Organizer,
            Creator = organizer,
            Title = "Friday game",
            MatchTime = DateTime.UtcNow.AddDays(2),
            MaxPlayers = 4,
            CurrentPlayers = 1,
            Status = "open",
            IsPublic = true
        };

        stadiums.Setup(r => r.GetByIdAsync(stadium.Id)).ReturnsAsync(stadium);
        matches.Setup(r => r.GetByIdAsync(meeting.Id)).ReturnsAsync(meeting);
        matches.Setup(r => r.CreateAsync(It.IsAny<Match>())).Callback<Match>(m => createdMatch = m).ReturnsAsync(1);
        users.Setup(r => r.GetByIdAsync(Organizer)).ReturnsAsync(organizer);
        users.Setup(r => r.GetByIdAsync(Friend)).ReturnsAsync(friend);
        users.Setup(r => r.GetByEmailAsync("friend@test.uz")).ReturnsAsync(friend);
        users.Setup(r => r.GetByUserNameAsync("friend")).ReturnsAsync(friend);
        requests.Setup(r => r.CreateAsync(It.IsAny<MatchRequest>())).Callback<MatchRequest>(r => savedRequest = r).ReturnsAsync(1);
        requests.Setup(r => r.UpdateAsync(It.IsAny<MatchRequest>())).Callback<MatchRequest>(r => savedRequest = r).ReturnsAsync(1);
        requests.Setup(r => r.GetByMatchIdAsync(meeting.Id)).ReturnsAsync(() => meeting.Requests);
    }

    private MatchService CreateService(string? userId) => new(
        matches.Object, requests.Object, bookings.Object, stadiums.Object, games.Object, users.Object,
        notifications.Object, TestFactory.HttpContextFor(userId), NullLogger<MatchService>.Instance, TestFactory.Mapper);

    // ---------- Создание ----------

    [Fact]
    public async Task Create_FromBooking_TakesStadiumAndTimeFromBooking()
    {
        var booking = new Booking
        {
            Id = Guid.NewGuid(), StadiumId = stadium.Id, UserId = Organizer, Status = "confirmed",
            StartTime = DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(3).AddHours(19), DateTimeKind.Utc)
        };
        bookings.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);

        var result = await CreateService(Organizer).CreateMatchAsync(new CreateMatchDTOs
        {
            BookingId = booking.Id, StadiumId = Guid.NewGuid(), MatchTime = DateTime.UtcNow.AddYears(1), MaxPlayers = 10, Title = "Game"
        });

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(stadium.Id, createdMatch!.StadiumId);
        Assert.Equal(booking.StartTime, createdMatch.MatchTime);
        Assert.Equal(1, createdMatch.CurrentPlayers);
        Assert.Equal("open", createdMatch.Status);
    }

    [Fact]
    public async Task Create_FromSomeoneElsesBooking_IsForbidden()
    {
        var booking = new Booking { Id = Guid.NewGuid(), StadiumId = stadium.Id, UserId = "other", Status = "confirmed", StartTime = DateTime.UtcNow.AddDays(1) };
        bookings.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);

        var result = await CreateService(Organizer).CreateMatchAsync(new CreateMatchDTOs { BookingId = booking.Id, MaxPlayers = 10 });

        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task Create_FromCancelledBooking_IsRejected()
    {
        var booking = new Booking { Id = Guid.NewGuid(), StadiumId = stadium.Id, UserId = Organizer, Status = "cancelled", StartTime = DateTime.UtcNow.AddDays(1) };
        bookings.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);

        var result = await CreateService(Organizer).CreateMatchAsync(new CreateMatchDTOs { BookingId = booking.Id, MaxPlayers = 10 });

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Create_InThePast_IsRejected()
    {
        var result = await CreateService(Organizer).CreateMatchAsync(new CreateMatchDTOs
        {
            StadiumId = stadium.Id, MatchTime = DateTime.UtcNow.AddHours(-1), MaxPlayers = 10
        });

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Create_WithGameNotInstalledInClub_IsRejected()
    {
        var game = new SupportedGame { Id = Guid.NewGuid(), ClubId = Guid.NewGuid(), GameName = "CS2", IsInstalled = true };
        games.Setup(r => r.GetByIdAsync(game.Id)).ReturnsAsync(game);

        var result = await CreateService(Organizer).CreateMatchAsync(new CreateMatchDTOs
        {
            StadiumId = stadium.Id, MatchTime = DateTime.UtcNow.AddDays(1), MaxPlayers = 10, GameId = game.Id
        });

        Assert.Equal(400, result.StatusCode);
        Assert.Contains("not installed", result.Message);
    }

    // ---------- Приглашения ----------

    [Theory]
    [InlineData("friend@test.uz", null, null)]
    [InlineData(null, "friend", null)]
    [InlineData(null, null, Friend)]
    public async Task Invite_ByEmailUsernameOrId_CreatesInvitationAndNotifies(string? email, string? userName, string? userId)
    {
        var result = await CreateService(Organizer).InviteAsync(meeting.Id, new InviteToMatchDTOs
        {
            Email = email, UserName = userName, UserId = userId
        });

        Assert.Equal(201, result.StatusCode);
        Assert.Equal(Friend, savedRequest!.UserId);
        Assert.Equal("invitation", savedRequest.Type);
        Assert.Equal("invited", savedRequest.Status);
        Assert.Equal(Organizer, savedRequest.InvitedById);
        notifications.Verify(n => n.NotifyAsync(Friend, "meeting_invite", It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task Invite_ByNonOrganizer_IsForbidden()
    {
        var result = await CreateService(Friend).InviteAsync(meeting.Id, new InviteToMatchDTOs { UserId = Organizer });

        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task Invite_Self_IsRejected()
    {
        var result = await CreateService(Organizer).InviteAsync(meeting.Id, new InviteToMatchDTOs { UserId = Organizer });

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Invite_WithoutTarget_IsRejected()
    {
        var result = await CreateService(Organizer).InviteAsync(meeting.Id, new InviteToMatchDTOs());

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Invite_BlockedUser_ReturnsNotFound()
    {
        friend.IsActive = false;

        var result = await CreateService(Organizer).InviteAsync(meeting.Id, new InviteToMatchDTOs { UserId = Friend });

        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task Invite_AlreadyInvited_ReturnsConflict()
    {
        requests.Setup(r => r.GetByUserAndMatchAsync(Friend, meeting.Id))
            .ReturnsAsync(new MatchRequest { Id = Guid.NewGuid(), UserId = Friend, MatchId = meeting.Id, Status = "invited", Type = "invitation" });

        var result = await CreateService(Organizer).InviteAsync(meeting.Id, new InviteToMatchDTOs { UserId = Friend });

        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task Invite_AfterDecline_ReusesInvitation()
    {
        var declined = new MatchRequest { Id = Guid.NewGuid(), UserId = Friend, MatchId = meeting.Id, Status = "declined", Type = "invitation" };
        requests.Setup(r => r.GetByUserAndMatchAsync(Friend, meeting.Id)).ReturnsAsync(declined);

        var result = await CreateService(Organizer).InviteAsync(meeting.Id, new InviteToMatchDTOs { UserId = Friend });

        Assert.Equal(201, result.StatusCode);
        Assert.Equal("invited", declined.Status);
        requests.Verify(r => r.UpdateAsync(declined), Times.Once);
        requests.Verify(r => r.CreateAsync(It.IsAny<MatchRequest>()), Times.Never);
    }

    [Theory]
    [InlineData("full")]
    [InlineData("cancelled")]
    public async Task Invite_ToClosedMatch_IsRejected(string status)
    {
        meeting.Status = status;

        var result = await CreateService(Organizer).InviteAsync(meeting.Id, new InviteToMatchDTOs { UserId = Friend });

        Assert.Equal(400, result.StatusCode);
    }

    // ---------- Ответ на приглашение ----------

    private MatchRequest Invitation(string status = "invited")
    {
        var invitation = new MatchRequest
        {
            Id = Guid.NewGuid(), MatchId = meeting.Id, Match = meeting, UserId = Friend, Type = "invitation", Status = status
        };
        requests.Setup(r => r.GetByIdAsync(invitation.Id)).ReturnsAsync(invitation);
        return invitation;
    }

    [Fact]
    public async Task Accept_AddsPlayerAndNotifiesOrganizer()
    {
        var invitation = Invitation();

        var result = await CreateService(Friend).RespondToInvitationAsync(invitation.Id, accept: true);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("accepted", invitation.Status);
        Assert.NotNull(invitation.ResponsedAt);
        Assert.Equal(2, meeting.CurrentPlayers);
        notifications.Verify(n => n.NotifyAsync(Organizer, "invitation_response", "Invitation accepted", It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task Accept_LastSlot_MarksMatchFull()
    {
        meeting.CurrentPlayers = 3;
        var invitation = Invitation();

        await CreateService(Friend).RespondToInvitationAsync(invitation.Id, accept: true);

        Assert.Equal("full", meeting.Status);
    }

    [Fact]
    public async Task Accept_TeamFormat_AssignsTeam()
    {
        meeting.TournamentFormat = "2v2";
        var invitation = Invitation();

        await CreateService(Friend).RespondToInvitationAsync(invitation.Id, accept: true);

        Assert.Equal(2, invitation.Team); // создатель в команде 1 → первый игрок в команду 2
    }

    [Fact]
    public async Task Decline_DoesNotChangePlayerCount()
    {
        var invitation = Invitation();

        var result = await CreateService(Friend).RespondToInvitationAsync(invitation.Id, accept: false);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("declined", invitation.Status);
        Assert.Equal(1, meeting.CurrentPlayers);
    }

    [Fact]
    public async Task Respond_ToSomeoneElsesInvitation_IsForbidden()
    {
        var invitation = Invitation();

        var result = await CreateService("intruder").RespondToInvitationAsync(invitation.Id, accept: true);

        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task Respond_Twice_IsRejected()
    {
        var invitation = Invitation(status: "accepted");

        var result = await CreateService(Friend).RespondToInvitationAsync(invitation.Id, accept: true);

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Accept_WhenMatchIsFull_IsRejected()
    {
        meeting.Status = "full";
        var invitation = Invitation();

        var result = await CreateService(Friend).RespondToInvitationAsync(invitation.Id, accept: true);

        Assert.Equal(400, result.StatusCode);
        Assert.Equal("invited", invitation.Status);
    }

    // ---------- Списки и приватность ----------

    private MatchFilter? lastFilter;

    private void CaptureFilter() =>
        matches.Setup(r => r.GetAllAsync(It.IsAny<MatchFilter>()))
            .Callback<MatchFilter>(f => lastFilter = f)
            .ReturnsAsync(Domain.ApiResponse.PagedResponse<Match>.Success([], 0, 1, 10));

    [Fact]
    public async Task PublicLists_HidePrivateMeetings_ForRegularUsers()
    {
        CaptureFilter();
        var service = CreateService(Friend);
        var page = new Domain.Pagination.ValidFilter { PageNumber = 2, PageSize = 5 };

        await service.GetAllMatchesAsync(new MatchFilter());
        Assert.True(lastFilter!.IsPublic);

        await service.GetUpcomingMatchesAsync(page);
        Assert.True(lastFilter!.IsPublic);
        Assert.True(lastFilter.ExcludeCancelled);
        Assert.Equal((2, 5), (lastFilter.PageNumber, lastFilter.PageSize));

        await service.GetMatchesByStadiumIdAsync(stadium.Id, page);
        Assert.True(lastFilter!.IsPublic);
        Assert.Equal(stadium.Id, lastFilter.StadiumId);
    }

    [Fact]
    public async Task PublicLists_AdminSeesPrivateMeetings()
    {
        CaptureFilter();

        await new MatchService(matches.Object, requests.Object, bookings.Object, stadiums.Object, games.Object, users.Object,
                notifications.Object, TestFactory.HttpContextFor("admin", "Admin"), NullLogger<MatchService>.Instance, TestFactory.Mapper)
            .GetAllMatchesAsync(new MatchFilter());

        Assert.Null(lastFilter!.IsPublic);
    }

    [Fact]
    public async Task MyMatches_FilterByParticipant_IncludesPrivate()
    {
        CaptureFilter();

        await CreateService(Friend).GetMyMatchesAsync(new Domain.Pagination.ValidFilter());

        Assert.Equal(Friend, lastFilter!.ParticipantId);
        Assert.Null(lastFilter.IsPublic);
    }

    [Fact]
    public async Task MatchesByDate_CoversWholeUtcDay()
    {
        CaptureFilter();

        await CreateService(Friend).GetMatchesByDateAsync(new DateTime(2026, 12, 10, 15, 30, 0), new Domain.Pagination.ValidFilter());

        Assert.Equal(new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), lastFilter!.From);
        Assert.Equal(new DateTime(2026, 12, 11, 0, 0, 0, DateTimeKind.Utc).AddTicks(-1), lastFilter.To);
    }

    [Theory]
    [InlineData(Organizer, true)]
    [InlineData(Friend, false)]   // не участник
    [InlineData(null, false)]     // аноним
    public async Task GetById_PrivateMeeting_OnlyForInvolved(string? userId, bool visible)
    {
        meeting.IsPublic = false;

        var result = await CreateService(userId).GetMatchByIdAsync(meeting.Id);

        Assert.Equal(visible ? 200 : 404, result.StatusCode);
    }

    [Theory]
    [InlineData("accepted")]
    [InlineData("invited")]
    public async Task GetById_PrivateMeeting_VisibleToParticipantsAndInvited(string status)
    {
        meeting.IsPublic = false;
        meeting.Requests = [new MatchRequest { Id = Guid.NewGuid(), UserId = Friend, MatchId = meeting.Id, Status = status }];

        var result = await CreateService(Friend).GetMatchByIdAsync(meeting.Id);

        Assert.True(result.IsSuccess, result.Message);
    }

    // ---------- Присоединение к публичной встрече ----------

    [Fact]
    public async Task Join_PublicMatch_ApprovesImmediately()
    {
        var result = await CreateService(Friend).JoinPublicMatchAsync(meeting.Id);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("approved", savedRequest!.Status);
        Assert.Equal(Friend, savedRequest.UserId);
        Assert.Equal(2, meeting.CurrentPlayers);
        matches.Verify(r => r.UpdateAsync(meeting), Times.Once);
    }

    [Fact]
    public async Task Join_PrivateMatch_IsForbidden()
    {
        meeting.IsPublic = false;

        var result = await CreateService(Friend).JoinPublicMatchAsync(meeting.Id);

        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task Join_OwnMatch_IsRejected()
    {
        var result = await CreateService(Organizer).JoinPublicMatchAsync(meeting.Id);

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Join_AlreadyStarted_IsRejected()
    {
        meeting.MatchTime = DateTime.UtcNow.AddMinutes(-5);

        var result = await CreateService(Friend).JoinPublicMatchAsync(meeting.Id);

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Join_Twice_ReturnsConflict()
    {
        meeting.Requests = [new MatchRequest { Id = Guid.NewGuid(), UserId = Friend, MatchId = meeting.Id, Status = "approved" }];

        var result = await CreateService(Friend).JoinPublicMatchAsync(meeting.Id);

        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task Join_FullMatch_IsRejected()
    {
        meeting.Status = "full";

        var result = await CreateService(Friend).JoinPublicMatchAsync(meeting.Id);

        Assert.Equal(400, result.StatusCode);
    }
}
