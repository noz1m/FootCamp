using System.Net;
using IntegrationTests.Support;

namespace IntegrationTests;

[Collection(ApiCollection.Name)]
public class PaginationAndPrivacyTests(ApiFactory factory)
{
    private readonly ApiClient api = new(factory.CreateClient());

    [Fact]
    public async Task MyBookings_ArePaged_InDatabase()
    {
        var owner = await api.RegisterAndLoginAsync("owner", "Manager");
        var stadiumId = await Scenario.CreateStadiumAsync(api, owner);
        var user = await api.RegisterAndLoginAsync("pager");
        for (var i = 0; i < 3; i++)
            await Scenario.BookAsync(api, user, stadiumId, Scenario.Day(10 + i).AddHours(12), hours: 1);

        var page1 = await api.CallAsync(HttpMethod.Get, "/api/bookings/my?pageNumber=1&pageSize=2", user);
        Assert.Equal(3, page1.GetProperty("totalRecords").GetInt32());
        Assert.Equal(2, page1.GetProperty("totalPages").GetInt32());
        Assert.Equal(2, page1.Data().GetArrayLength());

        var page2 = await api.CallAsync(HttpMethod.Get, "/api/bookings/my?pageNumber=2&pageSize=2", user);
        Assert.Equal(1, page2.Data().GetArrayLength());

        // страницы не пересекаются
        var ids = page1.Data().EnumerateArray().Concat(page2.Data().EnumerateArray()).Select(b => b.Id()).ToList();
        Assert.Equal(3, ids.Distinct().Count());

        // ближайшие первыми в «предстоящих»
        var upcoming = await api.CallAsync(HttpMethod.Get, "/api/bookings/my/upcoming?pageSize=3", user);
        var starts = upcoming.Data().EnumerateArray().Select(b => b.GetProperty("startTime").GetDateTime()).ToList();
        Assert.Equal(starts.OrderBy(s => s), starts);
    }

    [Fact]
    public async Task PageSize_IsCappedAt100()
    {
        var admin = await api.AdminTokenAsync();

        var list = await api.CallAsync(HttpMethod.Get, "/api/bookings?pageSize=100000", admin);

        Assert.Equal(100, list.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task PrivateMeeting_HiddenFromPublicListsAndStrangers()
    {
        var owner = await api.RegisterAndLoginAsync("owner", "Manager");
        var stadiumId = await Scenario.CreateStadiumAsync(api, owner);
        var organizer = await api.RegisterAndLoginAsync("organizer");
        var stranger = await api.RegisterAndLoginAsync("stranger");

        var meeting = (await api.CallAsync(HttpMethod.Post, "/api/meetings", organizer, new
        {
            stadiumId, matchTime = Scenario.Day(8).AddHours(18), maxPlayers = 10, pricePerPlayer = 0,
            title = "Private game", isPublic = false
        })).Data();
        var meetingId = meeting.Id();

        var publicList = await api.CallAsync(HttpMethod.Get, $"/api/matches/stadium/{stadiumId}", stranger);
        Assert.DoesNotContain(publicList.Data().EnumerateArray(), m => m.Id() == meetingId);

        await Scenario.ExpectAsync(api, HttpMethod.Get, $"/api/matches/{meetingId}", stranger, null, HttpStatusCode.NotFound);
        await Scenario.ExpectAsync(api, HttpMethod.Get, $"/api/matches/{meetingId}", null, null, HttpStatusCode.NotFound);
        await Scenario.ExpectAsync(api, HttpMethod.Get, $"/api/matches/{meetingId}", organizer, null, HttpStatusCode.OK);

        var mine = await api.CallAsync(HttpMethod.Get, "/api/matches/my", organizer);
        Assert.Contains(mine.Data().EnumerateArray(), m => m.Id() == meetingId);

        var adminList = await api.CallAsync(HttpMethod.Get, $"/api/matches/stadium/{stadiumId}", await api.AdminTokenAsync());
        Assert.Contains(adminList.Data().EnumerateArray(), m => m.Id() == meetingId);
    }
}
