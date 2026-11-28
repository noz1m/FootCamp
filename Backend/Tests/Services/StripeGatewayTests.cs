using System.Security.Cryptography;
using System.Text;
using Infrastructure.PaymentGateway;

namespace Tests.Services;

public class StripeGatewayTests
{
    private const string WebhookSecret = "whsec_test_secret";

    private static StripePaymentGateway Gateway() => new(new StripeOptions
    {
        SecretKey = "sk_test_x", WebhookSecret = WebhookSecret, SuccessUrl = "https://app/ok", CancelUrl = "https://app/cancel"
    });

    private static string Event(string type, string sessionId = "cs_test_1", string status = "complete", string paymentStatus = "paid", string objectType = "checkout.session") =>
        System.Text.Json.JsonSerializer.Serialize(new
        {
            id = "evt_1",
            @object = "event",
            api_version = "2025-01-27.acacia",
            created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            type,
            data = new { @object = new { id = sessionId, @object = objectType, status, payment_status = paymentStatus } }
        });

    // Подпись в формате Stripe: t=<unix>,v1=hex(HMAC-SHA256(secret, "<t>.<payload>"))
    private static string Sign(string payload, string secret = WebhookSecret, long? timestamp = null)
    {
        var t = timestamp ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{t}.{payload}"));
        return $"t={t},v1={Convert.ToHexString(hash).ToLowerInvariant()}";
    }

    [Theory]
    [InlineData(150.50, "usd", 15050)]
    [InlineData(250000, "uzs", 25000000)]
    [InlineData(1000, "jpy", 1000)]      // без дробной части
    [InlineData(99.995, "eur", 10000)]   // округление
    public void ToMinorUnits_RespectsCurrencyDecimals(decimal amount, string currency, long expected)
    {
        Assert.Equal(expected, StripePaymentGateway.ToMinorUnits(amount, currency));
    }

    [Theory]
    [InlineData("complete", "paid", GatewayPaymentStatus.Paid)]
    [InlineData("complete", "no_payment_required", GatewayPaymentStatus.Paid)]
    [InlineData("open", "unpaid", GatewayPaymentStatus.Pending)]
    [InlineData("complete", "unpaid", GatewayPaymentStatus.Pending)] // асинхронный способ оплаты ещё в процессе
    [InlineData("expired", "unpaid", GatewayPaymentStatus.Failed)]
    public void MapStatus_UsesPaymentStatusFirst(string status, string paymentStatus, GatewayPaymentStatus expected)
    {
        Assert.Equal(expected, StripePaymentGateway.MapStatus(status, paymentStatus));
    }

    [Fact]
    public void Webhook_ValidSignature_CompletedSession_IsPaid()
    {
        var payload = Event("checkout.session.completed");

        var result = Gateway().ParseWebhook(payload, Sign(payload));

        Assert.Equal(new GatewayWebhookEvent("cs_test_1", GatewayPaymentStatus.Paid), result);
    }

    [Fact]
    public void Webhook_ExpiredSession_IsFailed()
    {
        var payload = Event("checkout.session.expired", status: "expired", paymentStatus: "unpaid");

        Assert.Equal(GatewayPaymentStatus.Failed, Gateway().ParseWebhook(payload, Sign(payload))!.Status);
    }

    [Fact]
    public void Webhook_WrongSecret_IsRejected()
    {
        var payload = Event("checkout.session.completed");

        Assert.ThrowsAny<Exception>(() => Gateway().ParseWebhook(payload, Sign(payload, secret: "whsec_attacker")));
    }

    [Fact]
    public void Webhook_TamperedPayload_IsRejected()
    {
        var payload = Event("checkout.session.completed", paymentStatus: "unpaid");
        var signature = Sign(payload);
        var tampered = payload.Replace("\"unpaid\"", "\"paid\"");

        Assert.ThrowsAny<Exception>(() => Gateway().ParseWebhook(tampered, signature));
    }

    [Fact]
    public void Webhook_OldTimestamp_IsRejected()
    {
        // защита от повторной отправки перехваченного запроса (replay) — старше 5 минут не принимается
        var payload = Event("checkout.session.completed");

        Assert.ThrowsAny<Exception>(() =>
            Gateway().ParseWebhook(payload, Sign(payload, timestamp: DateTimeOffset.UtcNow.AddHours(-1).ToUnixTimeSeconds())));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Webhook_MissingSignature_IsRejected(string? signature)
    {
        Assert.ThrowsAny<Exception>(() => Gateway().ParseWebhook(Event("checkout.session.completed"), signature));
    }

    [Fact]
    public void Webhook_UnrelatedEvent_IsIgnored()
    {
        var payload = Event("checkout.session.created");

        Assert.Null(Gateway().ParseWebhook(payload, Sign(payload)));
    }

    [Fact]
    public void Sandbox_DoesNotSupportWebhooks()
    {
        Assert.Throws<NotSupportedException>(() => new SandboxPaymentGateway().ParseWebhook("{}", "sig"));
    }
}
