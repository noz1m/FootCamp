using Domain.DTOs.PaymentDTOs;
using Domain.Entities;
using Infrastructure.Bookings.Interfaces;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.Payments.Interfaces;
using Infrastructure.Payments.Services;
using Infrastructure.Services.Email.EmailInterface;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Tests.TestSupport;

namespace Tests.Services;

public class PaymentServiceTests
{
    private const string UserId = "user-1";

    private readonly Mock<IPaymentRepository> payments = new();
    private readonly Mock<IBookingRepository> bookings = new();
    private readonly Mock<INotificationService> notifications = new();
    private readonly Mock<IEmailService> email = new();
    private Infrastructure.PaymentGateway.IPaymentGateway gateway = new Infrastructure.PaymentGateway.SandboxPaymentGateway();

    private readonly Booking booking;
    private Payment? createdPayment;

    public PaymentServiceTests()
    {
        booking = new Booking
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            Stadium = new Stadium { Id = Guid.NewGuid(), Name = "Arena", OwnerId = "owner-1", Description = "d", Address = "a", City = "c" },
            StartTime = DateTime.UtcNow.AddDays(2),
            EndTime = DateTime.UtcNow.AddDays(2).AddHours(2),
            TotalPrice = 200,
            Status = "pending"
        };
        bookings.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);

        payments.Setup(r => r.CreateAsync(It.IsAny<Payment>()))
            .Callback<Payment>(p => createdPayment = p)
            .ReturnsAsync(1);
        payments.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Guid id) => createdPayment?.Id == id ? createdPayment : null);
    }

    private PaymentService CreateService(string? userId = UserId, params string[] roles) => new(
        payments.Object, bookings.Object, gateway, notifications.Object, email.Object,
        TestFactory.HttpContextFor(userId, roles), NullLogger<PaymentService>.Instance, TestFactory.Mapper);

    private CreatePaymentDTOs Pay(decimal amount) => new()
    {
        BookingId = booking.Id,
        Amount = amount,
        PaymentMethod = "card"
    };

    private Payment PendingPayment()
    {
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            Booking = booking,
            UserId = UserId,
            User = new ApplicationUser { Id = UserId, Email = "player@test.uz", FullName = "Player" },
            Amount = 200,
            PaymentMethod = "card",
            TransactionId = "txn_123",
            Status = "pending"
        };
        createdPayment = payment;
        return payment;
    }

    // ---------- Создание ----------

    [Fact]
    public async Task Create_FullAmount_CreatesPendingPaymentWithTransactionId()
    {
        var result = await CreateService().CreatePaymentAsync(Pay(200));

        Assert.True(result.IsSuccess, result.Message);
        Assert.NotNull(createdPayment);
        Assert.Equal("pending", createdPayment.Status);
        Assert.Equal(UserId, createdPayment.UserId);
        Assert.StartsWith("txn_", createdPayment.TransactionId);
    }

    [Fact]
    public async Task Create_LessThanTotalWithoutPrepayment_IsRejected()
    {
        var result = await CreateService().CreatePaymentAsync(Pay(100));

        Assert.Equal(400, result.StatusCode);
        payments.Verify(r => r.CreateAsync(It.IsAny<Payment>()), Times.Never);
    }

    [Theory]
    [InlineData(50, true)]   // ровно предоплата
    [InlineData(120, true)]  // между предоплатой и полной суммой
    [InlineData(200, true)]  // полная сумма
    [InlineData(49, false)]  // меньше предоплаты
    [InlineData(201, false)] // больше полной суммы
    public async Task Create_PartialPrepayment_AmountMustBeInRange(decimal amount, bool ok)
    {
        booking.PrepaymentAmount = 50;

        var result = await CreateService().CreatePaymentAsync(Pay(amount));

        Assert.Equal(ok, result.IsSuccess);
    }

    [Fact]
    public async Task Create_ForSomeoneElsesBooking_IsForbidden()
    {
        var result = await CreateService("intruder").CreatePaymentAsync(Pay(200));

        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task Create_ForNonPendingBooking_IsRejected()
    {
        booking.Status = "cancelled";

        var result = await CreateService().CreatePaymentAsync(Pay(200));

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Create_AlreadyPaid_ReturnsConflict()
    {
        payments.Setup(r => r.GetByBookingIdAsync(booking.Id))
            .ReturnsAsync(new Payment { Id = Guid.NewGuid(), Status = "completed", PaymentMethod = "card", UserId = UserId });

        var result = await CreateService().CreatePaymentAsync(Pay(200));

        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task Create_AfterFailedAttempt_ReusesExistingPaymentWithNewTransaction()
    {
        var failed = new Payment { Id = Guid.NewGuid(), Status = "failed", PaymentMethod = "cash", TransactionId = "txn_old", UserId = UserId };
        payments.Setup(r => r.GetByBookingIdAsync(booking.Id)).ReturnsAsync(failed);

        var result = await CreateService().CreatePaymentAsync(Pay(200));

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("pending", failed.Status);
        Assert.Equal("card", failed.PaymentMethod);
        Assert.NotEqual("txn_old", failed.TransactionId);
        payments.Verify(r => r.UpdateAsync(failed), Times.Once);
        payments.Verify(r => r.CreateAsync(It.IsAny<Payment>()), Times.Never);
    }

    // ---------- Вебхук шлюза ----------

    private Payment WebhookFor(Infrastructure.PaymentGateway.GatewayPaymentStatus status)
    {
        var payment = PendingPayment();
        payments.Setup(r => r.GetIdByTransactionIdAsync("txn_123")).ReturnsAsync(payment.Id);
        var mock = new Mock<Infrastructure.PaymentGateway.IPaymentGateway>();
        mock.Setup(g => g.ParseWebhook("payload", "sig"))
            .Returns(new Infrastructure.PaymentGateway.GatewayWebhookEvent("txn_123", status));
        gateway = mock.Object;
        return payment;
    }

    [Fact]
    public async Task Webhook_Paid_CompletesPaymentAndConfirmsBooking()
    {
        var payment = WebhookFor(Infrastructure.PaymentGateway.GatewayPaymentStatus.Paid);

        var result = await CreateService(userId: null).HandleWebhookAsync("payload", "sig");

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("completed", payment.Status);
        Assert.Equal("confirmed", booking.Status);
        email.Verify(e => e.SendPaymentReceiptAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task Webhook_DeliveredTwice_ProcessedOnce()
    {
        WebhookFor(Infrastructure.PaymentGateway.GatewayPaymentStatus.Paid);
        var service = CreateService(userId: null);

        await service.HandleWebhookAsync("payload", "sig");
        var second = await service.HandleWebhookAsync("payload", "sig");

        Assert.True(second.IsSuccess);
        payments.Verify(r => r.UpdateAsync(It.IsAny<Payment>()), Times.Once);
        notifications.Verify(n => n.NotifyAsync(UserId, "payment_completed", It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task Webhook_Failed_MarksPaymentFailed()
    {
        var payment = WebhookFor(Infrastructure.PaymentGateway.GatewayPaymentStatus.Failed);

        var result = await CreateService(userId: null).HandleWebhookAsync("payload", "sig");

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("failed", payment.Status);
        Assert.Equal("pending", booking.Status);
    }

    [Fact]
    public async Task Webhook_PaidAfterBookingCancelled_RefundsAutomatically()
    {
        var payment = WebhookFor(Infrastructure.PaymentGateway.GatewayPaymentStatus.Paid);
        Mock.Get(gateway).Setup(g => g.RefundAsync("txn_123", 200, It.IsAny<CancellationToken>())).ReturnsAsync("re_auto");
        booking.Status = "cancelled";

        var result = await CreateService(userId: null).HandleWebhookAsync("payload", "sig");

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("cancelled", booking.Status);
        Assert.Equal("refunded", payment.Status);
        Assert.Equal("re_auto", payment.RefundTransactionId);
        notifications.Verify(n => n.NotifyAsync(UserId, "payment_completed", "Payment refunded", It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task Webhook_PaidAfterBookingCancelled_RefundFails_FlagsManualRefund()
    {
        var payment = WebhookFor(Infrastructure.PaymentGateway.GatewayPaymentStatus.Paid);
        Mock.Get(gateway).Setup(g => g.RefundAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("stripe down"));
        booking.Status = "cancelled";

        var result = await CreateService(userId: null).HandleWebhookAsync("payload", "sig");

        Assert.True(result.IsSuccess, result.Message); // 200 — повтор вебхука не поможет, нужен ручной возврат
        Assert.Equal("completed", payment.Status);
        Assert.Contains("manual refund", result.Message);
    }

    [Fact]
    public async Task AdminRefund_GoesThroughGateway()
    {
        var payment = PendingPayment();
        payment.Status = "completed";
        var mock = new Mock<Infrastructure.PaymentGateway.IPaymentGateway>();
        mock.Setup(g => g.RefundAsync("txn_123", 200, It.IsAny<CancellationToken>())).ReturnsAsync("re_admin");
        gateway = mock.Object;

        var result = await CreateService("admin", "Admin").RefundPaymentAsync(payment.Id);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("refunded", payment.Status);
        Assert.Equal("re_admin", payment.RefundTransactionId);
    }

    [Fact]
    public async Task AdminRefund_GatewayFails_PaymentStaysCompleted()
    {
        var payment = PendingPayment();
        payment.Status = "completed";
        var mock = new Mock<Infrastructure.PaymentGateway.IPaymentGateway>();
        mock.Setup(g => g.RefundAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("declined"));
        gateway = mock.Object;

        var result = await CreateService("admin", "Admin").RefundPaymentAsync(payment.Id);

        Assert.Equal(502, result.StatusCode);
        Assert.Equal("completed", payment.Status);
    }

    [Fact]
    public async Task Webhook_UnknownTransaction_Acknowledged()
    {
        var mock = new Mock<Infrastructure.PaymentGateway.IPaymentGateway>();
        mock.Setup(g => g.ParseWebhook(It.IsAny<string>(), It.IsAny<string?>()))
            .Returns(new Infrastructure.PaymentGateway.GatewayWebhookEvent("txn_unknown", Infrastructure.PaymentGateway.GatewayPaymentStatus.Paid));
        gateway = mock.Object;

        var result = await CreateService(userId: null).HandleWebhookAsync("payload", "sig");

        Assert.Equal(200, result.StatusCode);
        payments.Verify(r => r.UpdateAsync(It.IsAny<Payment>()), Times.Never);
    }

    [Fact]
    public async Task Webhook_InvalidSignature_Returns400()
    {
        var mock = new Mock<Infrastructure.PaymentGateway.IPaymentGateway>();
        mock.Setup(g => g.ParseWebhook(It.IsAny<string>(), It.IsAny<string?>())).Throws(new Stripe.StripeException("bad signature"));
        gateway = mock.Object;

        var result = await CreateService(userId: null).HandleWebhookAsync("payload", "forged");

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Webhook_OnSandbox_Returns404()
    {
        var result = await CreateService(userId: null).HandleWebhookAsync("payload", "sig");

        Assert.Equal(404, result.StatusCode);
    }

    // ---------- Подтверждение ----------

    [Fact]
    public async Task Confirm_Success_CompletesPaymentConfirmsBookingAndSendsReceipt()
    {
        var payment = PendingPayment();

        var result = await CreateService().ConfirmPaymentAsync(new ConfirmPaymentDTOs
        {
            PaymentId = payment.Id, TransactionId = "txn_123", IsSuccess = true
        });

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("completed", payment.Status);
        Assert.NotNull(payment.CompletedAt);
        Assert.Equal("confirmed", booking.Status);
        email.Verify(e => e.SendPaymentReceiptAsync("player@test.uz", "Player", "Arena", 200, "card", "txn_123", It.IsAny<DateTime>()), Times.Once);
        notifications.Verify(n => n.NotifyAsync(UserId, "payment_completed", It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task Confirm_ReceiptEmailFails_PaymentIsStillCompleted()
    {
        var payment = PendingPayment();
        email.Setup(e => e.SendPaymentReceiptAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateTime>()))
            .ThrowsAsync(new InvalidOperationException("SMTP down"));

        var result = await CreateService().ConfirmPaymentAsync(new ConfirmPaymentDTOs
        {
            PaymentId = payment.Id, TransactionId = "txn_123", IsSuccess = true
        });

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("completed", payment.Status);
    }

    [Fact]
    public async Task Confirm_GatewayFailure_MarksPaymentFailedAndKeepsBookingPending()
    {
        var payment = PendingPayment();

        var result = await CreateService().ConfirmPaymentAsync(new ConfirmPaymentDTOs
        {
            PaymentId = payment.Id, TransactionId = "txn_123", IsSuccess = false
        });

        Assert.Equal(402, result.StatusCode);
        Assert.Equal("failed", payment.Status);
        Assert.Equal("pending", booking.Status);
    }

    [Fact]
    public async Task Create_UsesTransactionIdFromGateway()
    {
        var mock = new Mock<Infrastructure.PaymentGateway.IPaymentGateway>();
        mock.Setup(g => g.CreateCheckoutAsync(It.IsAny<Payment>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Infrastructure.PaymentGateway.GatewayCheckout("pi_stripe_123", "https://pay.example/checkout/123"));
        gateway = mock.Object;

        var result = await CreateService().CreatePaymentAsync(Pay(200));

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("pi_stripe_123", createdPayment!.TransactionId);
        Assert.Equal("https://pay.example/checkout/123", result.Data!.CheckoutUrl);
    }

    [Fact]
    public async Task Confirm_GatewaySaysNotPaidYet_KeepsPaymentPending()
    {
        var payment = PendingPayment();
        var mock = new Mock<Infrastructure.PaymentGateway.IPaymentGateway>();
        mock.Setup(g => g.GetStatusAsync("txn_123", It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Infrastructure.PaymentGateway.GatewayPaymentStatus.Pending);
        gateway = mock.Object;

        var result = await CreateService().ConfirmPaymentAsync(new ConfirmPaymentDTOs
        {
            PaymentId = payment.Id, TransactionId = "txn_123", IsSuccess = true
        });

        Assert.Equal(409, result.StatusCode);
        Assert.Equal("pending", payment.Status);
        Assert.Equal("pending", booking.Status);
    }

    [Fact]
    public async Task Confirm_RealGatewayDecides_ClientFlagIgnored()
    {
        // реальный шлюз сообщает о неудаче, хотя клиент прислал IsSuccess = true
        var payment = PendingPayment();
        var mock = new Mock<Infrastructure.PaymentGateway.IPaymentGateway>();
        mock.Setup(g => g.GetStatusAsync("txn_123", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Infrastructure.PaymentGateway.GatewayPaymentStatus.Failed);
        gateway = mock.Object;

        var result = await CreateService().ConfirmPaymentAsync(new ConfirmPaymentDTOs
        {
            PaymentId = payment.Id, TransactionId = "txn_123", IsSuccess = true
        });

        Assert.Equal(402, result.StatusCode);
        Assert.Equal("failed", payment.Status);
        Assert.Equal("pending", booking.Status);
    }

    [Fact]
    public async Task Confirm_WrongTransactionId_IsRejected()
    {
        var payment = PendingPayment();

        var result = await CreateService().ConfirmPaymentAsync(new ConfirmPaymentDTOs
        {
            PaymentId = payment.Id, TransactionId = "txn_fake", IsSuccess = true
        });

        Assert.Equal(400, result.StatusCode);
        Assert.Equal("pending", payment.Status);
    }

    [Fact]
    public async Task Confirm_AlreadyCompleted_IsRejected()
    {
        var payment = PendingPayment();
        payment.Status = "completed";

        var result = await CreateService().ConfirmPaymentAsync(new ConfirmPaymentDTOs
        {
            PaymentId = payment.Id, TransactionId = "txn_123", IsSuccess = true
        });

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Confirm_BySomeoneElse_IsForbidden()
    {
        var payment = PendingPayment();

        var result = await CreateService("intruder").ConfirmPaymentAsync(new ConfirmPaymentDTOs
        {
            PaymentId = payment.Id, TransactionId = "txn_123", IsSuccess = true
        });

        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task Confirm_ByAdmin_IsAllowed()
    {
        var payment = PendingPayment();

        var result = await CreateService("admin-1", "Admin").ConfirmPaymentAsync(new ConfirmPaymentDTOs
        {
            PaymentId = payment.Id, TransactionId = "txn_123", IsSuccess = true
        });

        Assert.True(result.IsSuccess, result.Message);
    }
}
