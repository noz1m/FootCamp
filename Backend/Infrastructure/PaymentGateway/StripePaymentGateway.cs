using Domain.Entities;
using Stripe;
using Stripe.Checkout;

namespace Infrastructure.PaymentGateway;

public class StripeOptions
{
    public string SecretKey { get; set; } = null!;     // sk_test_... / sk_live_... — только в user-secrets / переменных окружения
    public string WebhookSecret { get; set; } = null!; // whsec_... — для проверки подписи вебхука
    public string Currency { get; set; } = "uzs";
    public string SuccessUrl { get; set; } = null!;    // куда Stripe вернёт пользователя после оплаты
    public string CancelUrl { get; set; } = null!;
    public string? ApiBase { get; set; }               // только для тестов со stripe-mock (http://localhost:12111)
}

// Stripe Checkout: пользователь платит на странице Stripe (CheckoutUrl), результат приходит вебхуком
// checkout.session.completed / checkout.session.expired на POST /api/payments/webhook.
public class StripePaymentGateway : IPaymentGateway
{
    // Валюты без дробной части: сумма передаётся в Stripe как есть, остальные — в минимальных единицах (×100)
    private static readonly HashSet<string> ZeroDecimalCurrencies = new(StringComparer.OrdinalIgnoreCase)
    {
        "bif", "clp", "djf", "gnf", "jpy", "kmf", "krw", "mga", "pyg", "rwf", "ugx", "vnd", "vuv", "xaf", "xof", "xpf"
    };

    private readonly StripeOptions options;
    private readonly SessionService sessions;
    private readonly RefundService refunds;

    public StripePaymentGateway(StripeOptions options)
    {
        this.options = options;
        var client = new StripeClient(apiKey: options.SecretKey, apiBase: options.ApiBase);
        sessions = new SessionService(client);
        refunds = new RefundService(client);
    }

    public string Name => "Stripe";
    public bool IsSandbox => false;

    public static long ToMinorUnits(decimal amount, string currency) =>
        ZeroDecimalCurrencies.Contains(currency)
            ? (long)Math.Round(amount, MidpointRounding.AwayFromZero)
            : (long)Math.Round(amount * 100, MidpointRounding.AwayFromZero);

    public async Task<GatewayCheckout> CreateCheckoutAsync(Payment payment, CancellationToken ct = default)
    {
        var session = await sessions.CreateAsync(new SessionCreateOptions
        {
            Mode = "payment",
            ClientReferenceId = payment.Id.ToString(),
            SuccessUrl = options.SuccessUrl,
            CancelUrl = options.CancelUrl,
            Metadata = new Dictionary<string, string>
            {
                ["paymentId"] = payment.Id.ToString(),
                ["bookingId"] = payment.BookingId.ToString()
            },
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = options.Currency.ToLowerInvariant(),
                        UnitAmount = ToMinorUnits(payment.Amount, options.Currency),
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = $"Booking {payment.BookingId}"
                        }
                    }
                }
            ]
        }, cancellationToken: ct); // повторы при сетевых ошибках Stripe.net делает сам, со своим ключом идемпотентности

        return new GatewayCheckout(session.Id, session.Url);
    }

    // Флаг клиента игнорируется — статус спрашиваем у Stripe
    public async Task<GatewayPaymentStatus> GetStatusAsync(string transactionId, bool clientReportedSuccess, CancellationToken ct = default)
    {
        var session = await sessions.GetAsync(transactionId, cancellationToken: ct);
        return MapStatus(session.Status, session.PaymentStatus);
    }

    // Возврат делается по PaymentIntent, который Stripe создаёт для оплаченной Checkout Session
    public async Task<string> RefundAsync(string transactionId, decimal amount, CancellationToken ct = default)
    {
        var session = await sessions.GetAsync(transactionId, cancellationToken: ct);
        if (string.IsNullOrEmpty(session.PaymentIntentId))
            throw new InvalidOperationException($"Checkout session {transactionId} has no payment to refund.");

        var refund = await refunds.CreateAsync(new RefundCreateOptions
        {
            PaymentIntent = session.PaymentIntentId,
            Amount = ToMinorUnits(amount, options.Currency)
        }, cancellationToken: ct);

        return refund.Id;
    }

    public static GatewayPaymentStatus MapStatus(string? status, string? paymentStatus) =>
        paymentStatus is "paid" or "no_payment_required" ? GatewayPaymentStatus.Paid
        : status == "expired" ? GatewayPaymentStatus.Failed
        : GatewayPaymentStatus.Pending;

    public GatewayWebhookEvent? ParseWebhook(string payload, string? signature)
    {
        if (string.IsNullOrEmpty(signature))
            throw new StripeException("Missing Stripe-Signature header.");

        // Проверяет HMAC-подпись и срок (по умолчанию 5 минут) — поддельный запрос сюда не пройдёт
        var stripeEvent = EventUtility.ConstructEvent(payload, signature, options.WebhookSecret, throwOnApiVersionMismatch: false);

        if (stripeEvent.Data.Object is not Session session)
            return null;

        return stripeEvent.Type switch
        {
            EventTypes.CheckoutSessionCompleted or EventTypes.CheckoutSessionAsyncPaymentSucceeded
                => new GatewayWebhookEvent(session.Id, MapStatus(session.Status, session.PaymentStatus)),
            EventTypes.CheckoutSessionExpired or EventTypes.CheckoutSessionAsyncPaymentFailed
                => new GatewayWebhookEvent(session.Id, GatewayPaymentStatus.Failed),
            _ => null
        };
    }
}
