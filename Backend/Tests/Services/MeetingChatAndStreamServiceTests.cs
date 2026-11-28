using Domain.DTOs.MeetingChatDTOs;
using Domain.Entities;
using Infrastructure.Matches.Interfaces;
using Infrastructure.MeetingChats.Interfaces;
using Infrastructure.MeetingChats.Services;
using Infrastructure.MeetingStreams.Services;
using Infrastructure.Notifications.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Match = Domain.Entities.Match;
using Tests.TestSupport;

namespace Tests.Services;

public abstract class MeetingTestBase
{
    protected const string Organizer = "org";
    protected const string Member = "member";
    protected const string Stranger = "stranger";

    protected readonly Mock<IMatchRepository> matches = new();
    protected readonly Match meeting;

    protected MeetingTestBase()
    {
        meeting = new Match
        {
            Id = Guid.NewGuid(),
            CreatorId = Organizer,
            Title = "CS2 cup",
            Status = "open",
            IsPublic = true,
            Requests =
            [
                new MatchRequest { Id = Guid.NewGuid(), UserId = Member, Status = "accepted" },
                new MatchRequest { Id = Guid.NewGuid(), UserId = "pending-user", Status = "pending" }
            ]
        };
        matches.Setup(r => r.GetByIdAsync(meeting.Id)).ReturnsAsync(meeting);
    }
}

public class MeetingChatServiceTests : MeetingTestBase
{
    private readonly Mock<IMeetingChatRepository> chat = new();
    private MeetingMessage? created;

    public MeetingChatServiceTests()
    {
        chat.Setup(r => r.CreateAsync(It.IsAny<MeetingMessage>()))
            .Callback<MeetingMessage>(m => created = m).ReturnsAsync(1);
        chat.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Guid id) => created?.Id == id ? created : null);
        chat.Setup(r => r.GetByMatchIdAsync(meeting.Id, It.IsAny<DateTime?>(), It.IsAny<int>()))
            .ReturnsAsync([]);
    }

    private readonly Mock<IMeetingChatNotifier> notifier = new();

    private MeetingChatService CreateService(string? userId, params string[] roles) => new(
        chat.Object, matches.Object, notifier.Object, TestFactory.HttpContextFor(userId, roles), NullLogger<MeetingChatService>.Instance);

    [Fact]
    public async Task Send_BroadcastsToRealtimeClients()
    {
        await CreateService(Member).SendMessageAsync(meeting.Id, new CreateMeetingMessageDTOs { Text = "hi" });

        notifier.Verify(n => n.MessageSentAsync(It.Is<GetMeetingMessageDTOs>(m => m.Text == "hi" && m.MatchId == meeting.Id)), Times.Once);
    }

    [Fact]
    public async Task Send_RealtimeFailure_StillSavesMessage()
    {
        notifier.Setup(n => n.MessageSentAsync(It.IsAny<GetMeetingMessageDTOs>())).ThrowsAsync(new InvalidOperationException("hub down"));

        var result = await CreateService(Member).SendMessageAsync(meeting.Id, new CreateMeetingMessageDTOs { Text = "hi" });

        Assert.Equal(201, result.StatusCode);
        chat.Verify(r => r.CreateAsync(It.IsAny<MeetingMessage>()), Times.Once);
    }

    [Fact]
    public async Task Send_ByStranger_IsNotBroadcast()
    {
        await CreateService(Stranger).SendMessageAsync(meeting.Id, new CreateMeetingMessageDTOs { Text = "spam" });

        notifier.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(Organizer, false, true)]
    [InlineData(Member, false, true)]
    [InlineData("pending-user", false, false)]
    [InlineData(Stranger, false, false)]
    [InlineData(Stranger, true, true)] // админ
    public async Task CanAccess_ForRealtimeRoom(string userId, bool isAdmin, bool expected)
    {
        Assert.Equal(expected, await CreateService(userId).CanAccessAsync(meeting.Id, userId, isAdmin));
    }

    [Fact]
    public async Task CanAccess_UnknownMeeting_IsFalse()
    {
        Assert.False(await CreateService(Member).CanAccessAsync(Guid.NewGuid(), Member, isAdmin: true));
    }

    [Theory]
    [InlineData(Organizer)]
    [InlineData(Member)]
    public async Task Send_ByParticipant_SavesTrimmedMessage(string userId)
    {
        var result = await CreateService(userId).SendMessageAsync(meeting.Id, new CreateMeetingMessageDTOs { Text = "  gl hf  " });

        Assert.Equal(201, result.StatusCode);
        Assert.Equal("gl hf", created!.Text);
        Assert.Equal(userId, created.UserId);
    }

    [Theory]
    [InlineData(Stranger)]
    [InlineData("pending-user")] // запрос ещё не одобрен
    public async Task Send_ByNonParticipant_IsForbidden(string userId)
    {
        var result = await CreateService(userId).SendMessageAsync(meeting.Id, new CreateMeetingMessageDTOs { Text = "hi" });

        Assert.Equal(403, result.StatusCode);
        chat.Verify(r => r.CreateAsync(It.IsAny<MeetingMessage>()), Times.Never);
    }

    [Fact]
    public async Task Send_WhitespaceOnly_IsRejected()
    {
        var result = await CreateService(Member).SendMessageAsync(meeting.Id, new CreateMeetingMessageDTOs { Text = "   " });

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Send_ToCancelledMeeting_IsRejected()
    {
        meeting.Status = "cancelled";

        var result = await CreateService(Member).SendMessageAsync(meeting.Id, new CreateMeetingMessageDTOs { Text = "hi" });

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Read_ByAdmin_IsAllowedEvenIfNotParticipant()
    {
        var result = await CreateService("admin", "Admin").GetMessagesAsync(meeting.Id, null, 50);

        Assert.True(result.IsSuccess, result.Message);
    }

    [Fact]
    public async Task Read_ByStranger_IsForbidden()
    {
        var result = await CreateService(Stranger).GetMessagesAsync(meeting.Id, null, 50);

        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task Read_ClampsPageSize()
    {
        await CreateService(Member).GetMessagesAsync(meeting.Id, null, 10_000);

        chat.Verify(r => r.GetByMatchIdAsync(meeting.Id, null, 100), Times.Once);
    }

    [Fact]
    public async Task Read_ReturnsChronologicalOrder()
    {
        var now = DateTime.UtcNow;
        chat.Setup(r => r.GetByMatchIdAsync(meeting.Id, It.IsAny<DateTime?>(), It.IsAny<int>())).ReturnsAsync(
        [
            new MeetingMessage { Id = Guid.NewGuid(), MatchId = meeting.Id, UserId = Member, Text = "second", CreatedAt = now },
            new MeetingMessage { Id = Guid.NewGuid(), MatchId = meeting.Id, UserId = Member, Text = "first", CreatedAt = now.AddMinutes(-1) }
        ]);

        var result = await CreateService(Member).GetMessagesAsync(meeting.Id, null, 50);

        Assert.Equal(["first", "second"], result.Data!.Select(m => m.Text));
    }

    [Fact]
    public async Task Read_UnknownMeeting_ReturnsNotFound()
    {
        var result = await CreateService(Member).GetMessagesAsync(Guid.NewGuid(), null, 50);

        Assert.Equal(404, result.StatusCode);
    }

    private MeetingMessage ExistingMessage(string author)
    {
        var message = new MeetingMessage { Id = Guid.NewGuid(), MatchId = meeting.Id, UserId = author, Text = "x" };
        chat.Setup(r => r.GetByIdAsync(message.Id)).ReturnsAsync(message);
        return message;
    }

    [Theory]
    [InlineData(Member)]     // автор
    [InlineData(Organizer)]  // модерация организатором
    public async Task Delete_ByAuthorOrOrganizer_IsAllowed(string userId)
    {
        var message = ExistingMessage(Member);

        var result = await CreateService(userId).DeleteMessageAsync(meeting.Id, message.Id);

        Assert.True(result.IsSuccess, result.Message);
        chat.Verify(r => r.DeleteAsync(message), Times.Once);
    }

    [Fact]
    public async Task Delete_SomeoneElsesMessage_IsForbidden()
    {
        var message = ExistingMessage(Organizer);

        var result = await CreateService(Member).DeleteMessageAsync(meeting.Id, message.Id);

        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task Delete_MessageFromAnotherMeeting_ReturnsNotFound()
    {
        var message = ExistingMessage(Member);
        message.MatchId = Guid.NewGuid();

        var result = await CreateService(Member).DeleteMessageAsync(meeting.Id, message.Id);

        Assert.Equal(404, result.StatusCode);
    }
}

public class MeetingStreamServiceTests : MeetingTestBase
{
    private readonly Mock<INotificationService> notifications = new();

    private MeetingStreamService CreateService(string? userId, params string[] roles) => new(
        matches.Object, notifications.Object, TestFactory.HttpContextFor(userId, roles), NullLogger<MeetingStreamService>.Instance);

    [Fact]
    public async Task SetStream_ByOrganizer_SavesAndNotifiesParticipants()
    {
        var result = await CreateService(Organizer).SetStreamAsync(meeting.Id, new SetStreamDTOs { StreamUrl = "https://www.twitch.tv/cup" });

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("https://www.twitch.tv/cup", meeting.StreamUrl);
        matches.Verify(r => r.UpdateAsync(meeting), Times.Once);
        // уведомляется только подтверждённый участник, не организатор и не ожидающий
        notifications.Verify(n => n.NotifyAsync(Member, "meeting_stream", It.IsAny<string>(), It.Is<string>(m => m.Contains("Twitch"))), Times.Once);
        notifications.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetStream_SameUrlAgain_DoesNotNotifyTwice()
    {
        meeting.StreamUrl = "https://www.twitch.tv/cup";

        await CreateService(Organizer).SetStreamAsync(meeting.Id, new SetStreamDTOs { StreamUrl = "https://www.twitch.tv/cup" });

        notifications.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetStream_EmptyUrl_RemovesStream()
    {
        meeting.StreamUrl = "https://www.twitch.tv/cup";

        var result = await CreateService(Organizer).SetStreamAsync(meeting.Id, new SetStreamDTOs { StreamUrl = "" });

        Assert.True(result.IsSuccess, result.Message);
        Assert.Null(meeting.StreamUrl);
    }

    [Fact]
    public async Task SetStream_InvalidUrl_IsRejected()
    {
        var result = await CreateService(Organizer).SetStreamAsync(meeting.Id, new SetStreamDTOs { StreamUrl = "https://evil.com/stream" });

        Assert.Equal(400, result.StatusCode);
        matches.Verify(r => r.UpdateAsync(It.IsAny<Match>()), Times.Never);
    }

    [Fact]
    public async Task SetStream_ByParticipant_IsForbidden()
    {
        var result = await CreateService(Member).SetStreamAsync(meeting.Id, new SetStreamDTOs { StreamUrl = "https://www.twitch.tv/cup" });

        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task Qr_PublicMeeting_IsAvailableAnonymously()
    {
        meeting.StreamUrl = "https://youtu.be/abc";

        var result = await CreateService(null).GetStreamQrAsync(meeting.Id);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(0x89, result.Data![0]);
    }

    [Fact]
    public async Task Qr_PrivateMeeting_HiddenFromStrangers()
    {
        meeting.StreamUrl = "https://youtu.be/abc";
        meeting.IsPublic = false;

        Assert.Equal(404, (await CreateService(Stranger).GetStreamQrAsync(meeting.Id)).StatusCode);
        Assert.True((await CreateService(Member).GetStreamQrAsync(meeting.Id)).IsSuccess);
    }

    [Fact]
    public async Task Qr_WithoutStream_ReturnsNotFound()
    {
        var result = await CreateService(Organizer).GetStreamQrAsync(meeting.Id);

        Assert.Equal(404, result.StatusCode);
    }
}
