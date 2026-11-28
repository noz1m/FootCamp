using System.Net;

namespace IntegrationTests.Support;

// Общие шаги сценариев: стадион владельца, одобрение админом, бронь
public static class Scenario
{
    // Дата в будущем; время задаём в UTC, расписание у нового стадиона не задано — открыт круглосуточно
    public static DateTime Day(int daysAhead) => DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(daysAhead), DateTimeKind.Utc);

    public static async Task<Guid> CreateStadiumAsync(ApiClient api, string ownerToken, decimal pricePerHour = 100, bool approve = true)
    {
        var created = await api.CallAsync(HttpMethod.Post, "/api/stadiums", ownerToken, new
        {
            name = "Arena " + Guid.NewGuid().ToString("N")[..6],
            description = "Integration test stadium",
            address = "Amir Temur 1",
            city = "Tashkent",
            pricePerHour,
            capacity = 22,
            latitude = 41.3,
            longitude = 69.2,
            discountPercentage = 0,
            freeCancellationHours = 24,
            refundPercentage = 50
        });
        var id = created.Data().Id();

        if (approve)
        {
            var admin = await api.AdminTokenAsync();
            await api.CallAsync(HttpMethod.Put, $"/api/admin/stadiums/{id}/approve", admin);
        }
        return id;
    }

    public static async Task<Guid> BookAsync(ApiClient api, string token, Guid stadiumId, DateTime start, int hours = 2)
    {
        var booking = await api.CallAsync(HttpMethod.Post, "/api/bookings", token, new
        {
            stadiumId,
            startTime = start,
            endTime = start.AddHours(hours)
        });
        return booking.Data().Id();
    }

    // Оплата через песочницу: create → confirm (isSuccess = true)
    public static async Task<Guid> PayAsync(ApiClient api, string token, Guid bookingId, decimal amount)
    {
        var payment = (await api.CallAsync(HttpMethod.Post, "/api/payments/create", token, new
        {
            bookingId, amount, paymentMethod = "card"
        })).Data();

        await api.CallAsync(HttpMethod.Post, "/api/payments/confirm", token, new
        {
            paymentId = payment.Id(),
            transactionId = payment.Str("transactionId"),
            isSuccess = true
        });
        return payment.Id();
    }

    public static async Task ExpectAsync(ApiClient api, HttpMethod method, string url, string? token, object? body, HttpStatusCode status)
    {
        var response = await api.SendAsync(method, url, token, body);
        Assert.True(response.StatusCode == status,
            $"{method} {url} → {(int)response.StatusCode}, expected {(int)status}: {await response.Content.ReadAsStringAsync()}");
    }
}
