using Domain.Entities;

namespace Infrastructure.PaymentGateway;

public enum GatewayPaymentStatus
{
    Pending, // шлюз ещё не получил деньги (пользователь не завершил оплату)
    Paid,
    Failed
}

// Событие от шлюза (вебхук): какая транзакция и чем закончилась
public record GatewayWebhookEvent(string TransactionId, GatewayPaymentStatus Status);

// Платёж, созданный в шлюзе: ID транзакции и (для реальных шлюзов) ссылка на страницу оплаты
public record GatewayCheckout(string TransactionId, string? CheckoutUrl);

// Платёжный шлюз (Stripe, Payme, Click, ...). Итоговый статус оплаты всегда определяет шлюз, а не клиент.
// Сейчас подключён SandboxPaymentGateway; для реального шлюза — своя реализация + Payments:Provider в конфиге.
public interface IPaymentGateway
{
    string Name { get; }
    bool IsSandbox { get; }

    Task<GatewayCheckout> CreateCheckoutAsync(Payment payment, CancellationToken ct = default);

    // clientReportedSuccess учитывается только песочницей — реальный шлюз проверяет транзакцию у себя
    Task<GatewayPaymentStatus> GetStatusAsync(string transactionId, bool clientReportedSuccess, CancellationToken ct = default);

    // Возврат денег (полный или частичный). Возвращает ID возврата; при отказе шлюза — исключение.
    Task<string> RefundAsync(string transactionId, decimal amount, CancellationToken ct = default);

    // Разбор и проверка подписи вебхука. Неверная подпись — исключение; событие, которое нас не касается, — null.
    GatewayWebhookEvent? ParseWebhook(string payload, string? signature);
}
