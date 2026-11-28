using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using IntegrationTests.Support;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace IntegrationTests;

[Collection(ApiCollection.Name)]
public class UploadAndRealtimeTests(ApiFactory factory)
{
    private readonly ApiClient api = new(factory.CreateClient());

    // PNG 1×1
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    private async Task<HttpResponseMessage> UploadAsync(string url, string token, byte[] content, string fileName)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);

        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await api.Http.SendAsync(request);
    }

    [Fact]
    public async Task StadiumPhoto_ValidatedByContent_StoredAndDeleted()
    {
        var owner = await api.RegisterAndLoginAsync("owner", "Manager");
        var stadiumId = await Scenario.CreateStadiumAsync(api, owner);

        var html = await UploadAsync($"/api/stadiums/{stadiumId}/photos/upload", owner,
            Encoding.UTF8.GetBytes("<html><script>alert(1)</script></html>"), "photo.jpg");
        Assert.Equal(HttpStatusCode.BadRequest, html.StatusCode);

        var ok = await ApiClient.ReadAsync(
            await UploadAsync($"/api/stadiums/{stadiumId}/photos/upload", owner, Png, "photo.html"), HttpStatusCode.OK);
        var url = ok.Data().Str("photoUrl");
        Assert.EndsWith(".png", url); // расширение — по содержимому, а не по имени

        var path = Path.Combine(factory.UploadsRoot, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        Assert.Equal(Png, await File.ReadAllBytesAsync(path));

        await api.CallAsync(HttpMethod.Delete, $"/api/stadiums/{stadiumId}/photos/{ok.Data().Id()}", owner);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public async Task MeetingChat_DeliversMessagesInRealtime_OnlyToParticipants()
    {
        var owner = await api.RegisterAndLoginAsync("owner", "Manager");
        var stadiumId = await Scenario.CreateStadiumAsync(api, owner);
        var organizer = await api.RegisterAndLoginAsync("organizer");
        var member = await api.RegisterAndLoginAsync("member");
        var outsider = await api.RegisterAndLoginAsync("outsider");

        var meetingId = (await api.CallAsync(HttpMethod.Post, "/api/meetings", organizer, new
        {
            stadiumId, matchTime = Scenario.Day(9).AddHours(18), maxPlayers = 10, pricePerPlayer = 0,
            title = "Realtime game", isPublic = true
        })).Data().Id();
        await api.CallAsync(HttpMethod.Post, $"/api/cybersport/meetings/{meetingId}/join", member);

        await using var memberConnection = Connect(member);
        await using var outsiderConnection = Connect(outsider);

        var received = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        memberConnection.On<JsonElement>("MessageSent", m => received.TrySetResult(m));
        var outsiderGotMessage = false;
        outsiderConnection.On<JsonElement>("MessageSent", _ => outsiderGotMessage = true);

        await memberConnection.StartAsync();
        await outsiderConnection.StartAsync();
        Assert.True(await memberConnection.InvokeAsync<bool>("JoinMeeting", meetingId));
        Assert.False(await outsiderConnection.InvokeAsync<bool>("JoinMeeting", meetingId));

        await api.CallAsync(HttpMethod.Post, $"/api/meetings/{meetingId}/messages", organizer,
            new { text = "Kick-off at 18:00" }, HttpStatusCode.Created);

        var message = await received.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal("Kick-off at 18:00", message.GetProperty("text").GetString());

        await Task.Delay(500);
        Assert.False(outsiderGotMessage);
    }

    [Fact]
    public async Task Hub_RequiresAuthentication()
    {
        await using var connection = Connect("not-a-valid-token");

        await Assert.ThrowsAnyAsync<Exception>(() => connection.StartAsync());
    }

    // TestServer не поддерживает WebSocket через HttpMessageHandler — используем long polling
    private HubConnection Connect(string token) => new HubConnectionBuilder()
        .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/meeting-chat"), options =>
        {
            options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
            options.Transports = HttpTransportType.LongPolling;
            options.AccessTokenProvider = () => Task.FromResult<string?>(token);
        })
        .Build();
}
