using System.Net;
using IntegrationTests.Support;

namespace IntegrationTests;

[Collection(ApiCollection.Name)]
public class BookingFlowTests(ApiFactory factory)
{
    private readonly ApiClient api = new(factory.CreateClient());

    [Fact]
    public async Task UnapprovedStadium_HiddenFromUsers_AndNotBookable()
    {
        var owner = await api.RegisterAndLoginAsync("owner", "Manager");
        var stadiumId = await Scenario.CreateStadiumAsync(api, owner, approve: false);
        var user = await api.RegisterAndLoginAsync("player");

        await Scenario.ExpectAsync(api, HttpMethod.Get, $"/api/stadiums/{stadiumId}", user, null, HttpStatusCode.NotFound);
        await Scenario.ExpectAsync(api, HttpMethod.Get, $"/api/stadiums/{stadiumId}", owner, null, HttpStatusCode.OK);

        var start = Scenario.Day(3).AddHours(18);
        await Scenario.ExpectAsync(api, HttpMethod.Post, "/api/bookings", user,
            new { stadiumId, startTime = start, endTime = start.AddHours(1) }, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Book_Pay_Cancel_RefundsThroughGateway()
    {
        var owner = await api.RegisterAndLoginAsync("owner", "Manager");
        var stadiumId = await Scenario.CreateStadiumAsync(api, owner, pricePerHour: 100);
        var user = await api.RegisterAndLoginAsync("player");

        var start = Scenario.Day(5).AddHours(18);
        var bookingId = await Scenario.BookAsync(api, user, stadiumId, start, hours: 2);

        // пересечение по времени
        await Scenario.ExpectAsync(api, HttpMethod.Post, "/api/bookings", user,
            new { stadiumId, startTime = start.AddHours(1), endTime = start.AddHours(3) }, HttpStatusCode.Conflict);

        // клиент не может «оплатить» меньше полной суммы без предоплаты
        await Scenario.ExpectAsync(api, HttpMethod.Post, "/api/payments/create", user,
            new { bookingId, amount = 50, paymentMethod = "card" }, HttpStatusCode.BadRequest);

        var paymentId = await Scenario.PayAsync(api, user, bookingId, 200);
        var booking = await api.CallAsync(HttpMethod.Get, $"/api/bookings/{bookingId}", user);
        Assert.Equal("confirmed", booking.Data().Str("status"));

        // отмена за 5 дней: возврат 50% (правило стадиона) через шлюз
        var cancel = await api.CallAsync(HttpMethod.Put, $"/api/bookings/{bookingId}/cancel", user, new { reason = "changed plans" });
        Assert.Contains("100", cancel.Str("message"));

        var payment = (await api.CallAsync(HttpMethod.Get, $"/api/payments/{paymentId}", user)).Data();
        Assert.Equal("refunded", payment.Str("status"));
        Assert.Equal(100m, payment.GetProperty("refundedAmount").GetDecimal());
        Assert.StartsWith("re_sandbox_", payment.Str("refundTransactionId"));
    }

    [Fact]
    public async Task OwnerSeesStadiumBookings_OtherOwnerDoesNot()
    {
        var owner = await api.RegisterAndLoginAsync("owner", "Manager");
        var otherOwner = await api.RegisterAndLoginAsync("owner2", "Manager");
        var stadiumId = await Scenario.CreateStadiumAsync(api, owner);
        var user = await api.RegisterAndLoginAsync("player");
        await Scenario.BookAsync(api, user, stadiumId, Scenario.Day(6).AddHours(10));

        var list = await api.CallAsync(HttpMethod.Get, $"/api/stadiums/{stadiumId}/bookings", owner);
        Assert.Equal(1, list.GetProperty("totalRecords").GetInt32());

        await Scenario.ExpectAsync(api, HttpMethod.Get, $"/api/stadiums/{stadiumId}/bookings", otherOwner, null, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task PartialUpdate_ChangesOnlySentFields()
    {
        var owner = await api.RegisterAndLoginAsync("owner", "Manager");
        var stadiumId = await Scenario.CreateStadiumAsync(api, owner, pricePerHour: 150);

        await api.CallAsync(HttpMethod.Put, $"/api/stadiums/{stadiumId}", owner, new { name = "Renamed arena" });

        var stadium = (await api.CallAsync(HttpMethod.Get, $"/api/stadiums/{stadiumId}", owner)).Data();
        Assert.Equal("Renamed arena", stadium.Str("name"));
        Assert.Equal(150m, stadium.GetProperty("pricePerHour").GetDecimal());
        Assert.Equal(22, stadium.GetProperty("capacity").GetInt32());
        Assert.Equal(41.3, stadium.GetProperty("latitude").GetDouble());
        Assert.True(stadium.GetProperty("isActive").GetBoolean());
        Assert.Equal(50, stadium.GetProperty("refundPercentage").GetInt32());
    }

    [Fact]
    public async Task Review_OnlyAfterCompletedBooking()
    {
        var owner = await api.RegisterAndLoginAsync("owner", "Manager");
        var stadiumId = await Scenario.CreateStadiumAsync(api, owner);
        var user = await api.RegisterAndLoginAsync("player");
        await Scenario.BookAsync(api, user, stadiumId, Scenario.Day(7).AddHours(9));

        await Scenario.ExpectAsync(api, HttpMethod.Post, "/api/reviews", user,
            new { stadiumId, rating = 5, comment = "Great" }, HttpStatusCode.BadRequest);
    }
}
