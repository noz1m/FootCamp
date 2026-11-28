using Domain.Entities;

namespace Infrastructure.PaymentGateway;

// Тестовый шлюз для разработки: деньги не списываются, результат оплаты передаёт клиент (isSuccess в /confirm).
// В продакшене его использовать нельзя — при запуске не в Development пишется предупреждение.
public class SandboxPaymentGateway : IPaymentGateway
{
    public string Name => "Sandbox";
    public bool IsSandbox => true;

    public Task<GatewayCheckout> CreateCheckoutAsync(Payment payment, CancellationToken ct = default) =>
        Task.FromResult(new GatewayCheckout($"txn_{Guid.NewGuid():N}", CheckoutUrl: null));

    public Task<GatewayPaymentStatus> GetStatusAsync(string transactionId, bool clientReportedSuccess, CancellationToken ct = default) =>
        Task.FromResult(clientReportedSuccess ? GatewayPaymentStatus.Paid : GatewayPaymentStatus.Failed);

    public Task<string> RefundAsync(string transactionId, decimal amount, CancellationToken ct = default) =>
        Task.FromResult($"re_sandbox_{Guid.NewGuid():N}");

    // У песочницы нет вебхуков — оплата подтверждается через /confirm
    public GatewayWebhookEvent? ParseWebhook(string payload, string? signature) =>
        throw new NotSupportedException("The sandbox gateway does not send webhooks.");
}
