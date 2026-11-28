using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.PaymentDTOs;
using Domain.Entities;
using Domain.Filter;
using Domain.Pagination;
using Infrastructure.Bookings.Interfaces;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.PaymentGateway;
using Infrastructure.Payments.Interfaces;
using Infrastructure.Services.Email.EmailInterface;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Payments.Services;

public class PaymentService(
    IPaymentRepository paymentRepository,
    IBookingRepository bookingRepository,
    IPaymentGateway paymentGateway,
    INotificationService notificationService,
    IEmailService emailService,
    IHttpContextAccessor httpContextAccessor,
    ILogger<PaymentService> logger,
    IMapper mapper) : IPaymentService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private async Task<PagedResponse<GetPaymentDTOs>> PageAsync(PaymentFilter filter, string message)
    {
        var result = await paymentRepository.GetAllAsync(filter);
        var dto = mapper.Map<List<GetPaymentDTOs>>(result.Data ?? []);
        return PagedResponse<GetPaymentDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize, message);
    }

    // Все платежи (админ) — с фильтрами по пользователю, брони, статусу, сумме и датам
    public async Task<PagedResponse<GetPaymentDTOs>> GetAllPaymentsAsync(PaymentFilter filter)
    {
        try
        {
            return await PageAsync(filter, "Payments retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting all payments");
            return PagedResponse<GetPaymentDTOs>.Fail("Failed to retrieve payments.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetPaymentDTOs>> GetPaymentByIdAsync(Guid id)
    {
        try
        {
            var payment = await paymentRepository.GetByIdAsync(id);
            if (payment == null)
                return Response<GetPaymentDTOs>.Fail("Payment not found.", HttpStatusCode.NotFound);

            var dto = mapper.Map<GetPaymentDTOs>(payment);
            return Response<GetPaymentDTOs>.Success(dto, "Payment retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting payment with id: {Id}", id);
            return Response<GetPaymentDTOs>.Fail("Failed to retrieve payment.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetPaymentDTOs>> GetMyPaymentsAsync(ValidFilter page)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return PagedResponse<GetPaymentDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            return await PageAsync(new PaymentFilter { UserId = userId, PageNumber = page.PageNumber, PageSize = page.PageSize },
                "Your payments retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting user payments");
            return PagedResponse<GetPaymentDTOs>.Fail("Failed to retrieve payments.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<List<GetPaymentDTOs>>> GetPaymentsByBookingIdAsync(Guid bookingId)
    {
        try
        {
            var payment = await paymentRepository.GetByBookingIdAsync(bookingId);
            var payments = payment != null ? new List<Payment> { payment } : new List<Payment>();

            var dto = mapper.Map<List<GetPaymentDTOs>>(payments);
            return Response<List<GetPaymentDTOs>>.Success(dto, "Booking payments retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting payments for booking: {BookingId}", bookingId);
            return Response<List<GetPaymentDTOs>>.Fail("Failed to retrieve payments.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetPaymentDTOs>> GetPaymentsByStatusAsync(string status, ValidFilter page)
    {
        try
        {
            return await PageAsync(new PaymentFilter { Status = status, PageNumber = page.PageNumber, PageSize = page.PageSize },
                $"Payments with status '{status}' retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting payments by status: {Status}", status);
            return PagedResponse<GetPaymentDTOs>.Fail("Failed to retrieve payments.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetPaymentDTOs>> CreatePaymentAsync(CreatePaymentDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetPaymentDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var booking = await bookingRepository.GetByIdAsync(dto.BookingId);
            if (booking == null)
                return Response<GetPaymentDTOs>.Fail("Booking not found.", HttpStatusCode.NotFound);

            if (booking.UserId != userId)
                return Response<GetPaymentDTOs>.Fail("You can only pay for your own bookings.", HttpStatusCode.Forbidden);

            if (booking.Status != "pending")
                return Response<GetPaymentDTOs>.Fail($"Booking cannot be paid. Current status: {booking.Status}.", HttpStatusCode.BadRequest);

            // Полная предоплата или частичная (не меньше суммы предоплаты, указанной при бронировании)
            var minAmount = booking.PrepaymentAmount > 0 ? booking.PrepaymentAmount : booking.TotalPrice;
            if (dto.Amount < minAmount || dto.Amount > booking.TotalPrice)
                return Response<GetPaymentDTOs>.Fail(
                    booking.PrepaymentAmount > 0
                        ? $"Amount must be between the prepayment ({booking.PrepaymentAmount:F2}) and the total price ({booking.TotalPrice:F2})."
                        : $"Amount must be equal to the total price ({booking.TotalPrice:F2}).",
                    HttpStatusCode.BadRequest);

            // Платёж привязан к бронированию 1:1 — повторная попытка переиспользует существующий платёж
            var existing = await paymentRepository.GetByBookingIdAsync(dto.BookingId);
            if (existing is { Status: "completed" or "refunded" })
                return Response<GetPaymentDTOs>.Fail("This booking has already been paid.", HttpStatusCode.Conflict);

            Guid paymentId;
            GatewayCheckout checkout;

            if (existing != null)
            {
                existing.Amount = dto.Amount;
                existing.PaymentMethod = dto.PaymentMethod;
                // Транзакцию создаёт шлюз; клиент передаёт её ID обратно в /confirm после оплаты
                checkout = await paymentGateway.CreateCheckoutAsync(existing);
                existing.TransactionId = checkout.TransactionId;
                existing.Status = "pending";
                existing.CreatedAt = DateTime.UtcNow;
                existing.CompletedAt = null;
                existing.User = null!;
                await paymentRepository.UpdateAsync(existing);
                paymentId = existing.Id;
            }
            else
            {
                var payment = mapper.Map<Payment>(dto);
                payment.Id = Guid.NewGuid();
                payment.UserId = userId;
                payment.Status = "pending";
                payment.CreatedAt = DateTime.UtcNow;
                checkout = await paymentGateway.CreateCheckoutAsync(payment);
                payment.TransactionId = checkout.TransactionId;

                await paymentRepository.CreateAsync(payment);
                paymentId = payment.Id;
            }

            var result = await paymentRepository.GetByIdAsync(paymentId);
            var resultDto = mapper.MapOrDefault<GetPaymentDTOs>(result);
            if (resultDto != null)
                resultDto.CheckoutUrl = checkout.CheckoutUrl;

            return Response<GetPaymentDTOs>.Success(resultDto, "Payment created successfully. Confirm it with the transaction ID.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating payment");
            return Response<GetPaymentDTOs>.Fail("Failed to create payment.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetPaymentDTOs>> ConfirmPaymentAsync(ConfirmPaymentDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetPaymentDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var payment = await paymentRepository.GetByIdAsync(dto.PaymentId);
            if (payment == null)
                return Response<GetPaymentDTOs>.Fail("Payment not found.", HttpStatusCode.NotFound);

            var isAdmin = httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;
            if (payment.UserId != userId && !isAdmin)
                return Response<GetPaymentDTOs>.Fail("You are not authorized to confirm this payment.", HttpStatusCode.Forbidden);

            if (payment.TransactionId != dto.TransactionId)
                return Response<GetPaymentDTOs>.Fail("Transaction ID does not match.", HttpStatusCode.BadRequest);

            if (payment.Status != "pending")
                return Response<GetPaymentDTOs>.Fail($"Payment is already {payment.Status}.", HttpStatusCode.BadRequest);

            if (payment.Booking.Status != "pending")
                return Response<GetPaymentDTOs>.Fail($"Booking cannot be paid. Current status: {payment.Booking.Status}.", HttpStatusCode.BadRequest);

            // Итоговый статус определяет шлюз (в песочнице — флаг IsSuccess от клиента)
            var gatewayStatus = await paymentGateway.GetStatusAsync(payment.TransactionId!, dto.IsSuccess);
            if (gatewayStatus == GatewayPaymentStatus.Pending)
                return Response<GetPaymentDTOs>.Fail("Payment is not completed yet. Try again after paying.", HttpStatusCode.Conflict);

            if (gatewayStatus == GatewayPaymentStatus.Failed)
            {
                payment.Status = "failed";
                await paymentRepository.UpdateAsync(payment);

                return Response<GetPaymentDTOs>.Fail("Payment failed. Please create a new payment and try again.", HttpStatusCode.PaymentRequired);
            }

            await CompletePaymentAsync(payment);

            var result = await paymentRepository.GetByIdAsync(payment.Id);
            var resultDto = mapper.MapOrDefault<GetPaymentDTOs>(result);
            return Response<GetPaymentDTOs>.Success(resultDto, "Payment confirmed successfully. Booking is confirmed.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while confirming payment {PaymentId}", dto.PaymentId);
            return Response<GetPaymentDTOs>.Fail("Failed to confirm payment.", HttpStatusCode.InternalServerError);
        }
    }

    // Оплата прошла: платёж completed, бронь confirmed, квитанция на email и уведомление
    // Вебхук платёжного шлюза — единственный надёжный источник результата оплаты для реальных шлюзов.
    // Идемпотентен: шлюзы присылают одно событие повторно, пока не получат 2xx.
    public async Task<Response<bool>> HandleWebhookAsync(string payload, string? signature)
    {
        GatewayWebhookEvent? gatewayEvent;
        try
        {
            gatewayEvent = paymentGateway.ParseWebhook(payload, signature);
        }
        catch (NotSupportedException)
        {
            return Response<bool>.Fail($"{paymentGateway.Name} gateway does not support webhooks.", HttpStatusCode.NotFound);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Rejected payment webhook: invalid signature or payload");
            return Response<bool>.Fail("Invalid webhook signature.", HttpStatusCode.BadRequest);
        }

        try
        {
            if (gatewayEvent == null || gatewayEvent.Status == GatewayPaymentStatus.Pending)
                return Response<bool>.Success(true, "Event ignored.");

            var paymentId = await paymentRepository.GetIdByTransactionIdAsync(gatewayEvent.TransactionId);
            var payment = paymentId == null ? null : await paymentRepository.GetByIdAsync(paymentId.Value);
            if (payment == null)
            {
                // 200, чтобы шлюз не повторял событие бесконечно (платёж мог быть пересоздан)
                logger.LogWarning("Webhook for unknown transaction {TransactionId}", gatewayEvent.TransactionId);
                return Response<bool>.Success(true, "Unknown transaction.");
            }

            if (payment.Status != "pending")
                return Response<bool>.Success(true, $"Payment is already {payment.Status}.");

            if (gatewayEvent.Status == GatewayPaymentStatus.Failed)
            {
                payment.Status = "failed";
                await paymentRepository.UpdateAsync(payment);
                return Response<bool>.Success(true, "Payment marked as failed.");
            }

            if (payment.Booking.Status != "pending")
            {
                // Деньги пришли, но бронь уже отменена/завершена — бронь не подтверждаем и сразу возвращаем деньги
                payment.Status = "completed";
                payment.CompletedAt = DateTime.UtcNow;
                var bookingStatus = payment.Booking.Status;
                try
                {
                    await RefundThroughGatewayAsync(payment, payment.Amount);
                    await notificationService.NotifyAsync(payment.UserId, "payment_completed", "Payment refunded",
                        $"We received {payment.Amount:F2}, but the booking is already {bookingStatus}. The full amount has been refunded.");
                    return Response<bool>.Success(true, "Paid booking is not pending — payment refunded.");
                }
                catch (Exception ex)
                {
                    await paymentRepository.UpdateAsync(payment);
                    logger.LogError(ex, "Payment {PaymentId} was paid for booking {BookingId} in status {Status}, automatic refund failed. Manual refund required.",
                        payment.Id, payment.BookingId, bookingStatus);
                    await notificationService.NotifyAsync(payment.UserId, "payment_completed", "Payment received for a cancelled booking",
                        $"We received {payment.Amount:F2}, but the booking is already {bookingStatus}. The amount will be refunded — contact support if needed.");
                    return Response<bool>.Success(true, "Paid booking is not pending — manual refund required.");
                }
            }

            await CompletePaymentAsync(payment);
            return Response<bool>.Success(true, "Payment completed.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while handling payment webhook for {TransactionId}", gatewayEvent?.TransactionId);
            // 500 — шлюз повторит событие позже
            return Response<bool>.Fail("Failed to process webhook.", HttpStatusCode.InternalServerError);
        }
    }

    private async Task RefundThroughGatewayAsync(Payment payment, decimal amount)
    {
        var refundId = await paymentGateway.RefundAsync(payment.TransactionId!, amount);
        payment.Status = "refunded";
        payment.RefundedAmount = amount;
        payment.RefundTransactionId = refundId;
        payment.RefundedAt = DateTime.UtcNow;
        await paymentRepository.UpdateAsync(payment);
    }

    private async Task CompletePaymentAsync(Payment payment)
    {
        payment.Status = "completed";
        payment.CompletedAt = DateTime.UtcNow;
        payment.Booking.Status = "confirmed";
        await paymentRepository.UpdateAsync(payment);

        var stadiumName = payment.Booking.Stadium?.Name ?? "venue";

        try
        {
            if (payment.User?.Email != null)
                await emailService.SendPaymentReceiptAsync(payment.User.Email, payment.User.FullName, stadiumName,
                    payment.Amount, payment.PaymentMethod, payment.TransactionId, payment.CompletedAt.Value);
        }
        catch (Exception ex)
        {
            // Ошибка отправки квитанции не отменяет оплату
            logger.LogError(ex, "Failed to send payment receipt for payment {PaymentId}", payment.Id);
        }

        await notificationService.NotifyAsync(payment.UserId, "payment_completed", "Payment completed",
            $"Payment of {payment.Amount:F2} for your booking at '{stadiumName}' on " +
            $"{payment.Booking.StartTime:dd MMM yyyy, HH:mm} UTC was successful. Your booking is confirmed.");
    }

    public async Task<Response<GetPaymentDTOs>> UpdatePaymentAsync(Guid id, UpdatePaymentDTOs dto)
    {
        try
        {
            var payment = await paymentRepository.GetByIdAsync(id);
            if (payment == null)
                return Response<GetPaymentDTOs>.Fail("Payment not found.", HttpStatusCode.NotFound);

            mapper.Map(dto, payment);
            await paymentRepository.UpdateAsync(payment);

            var result = await paymentRepository.GetByIdAsync(id);
            var resultDto = mapper.MapOrDefault<GetPaymentDTOs>(result);

            return Response<GetPaymentDTOs>.Success(resultDto, "Payment updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating payment with id: {Id}", id);
            return Response<GetPaymentDTOs>.Fail("Failed to update payment.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> ProcessPaymentAsync(Guid id)
    {
        try
        {
            var payment = await paymentRepository.GetByIdAsync(id);
            if (payment == null)
                return Response<bool>.Fail("Payment not found.", HttpStatusCode.NotFound);

            if (payment.Status != "pending")
                return Response<bool>.Fail($"Payment is already {payment.Status}.", HttpStatusCode.BadRequest);

            await CompletePaymentAsync(payment);

            return Response<bool>.Success(true, "Payment processed successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while processing payment with id: {Id}", id);
            return Response<bool>.Fail("Failed to process payment.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> RefundPaymentAsync(Guid id)
    {
        try
        {
            var payment = await paymentRepository.GetByIdAsync(id);
            if (payment == null)
                return Response<bool>.Fail("Payment not found.", HttpStatusCode.NotFound);

            if (payment.Status != "completed")
                return Response<bool>.Fail("Only completed payments can be refunded.", HttpStatusCode.BadRequest);

            // Полный возврат через шлюз; статус меняем только после успешного ответа
            try
            {
                await RefundThroughGatewayAsync(payment, payment.Amount);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Gateway refund failed for payment {PaymentId}", id);
                return Response<bool>.Fail("Refund could not be processed by the payment provider.", HttpStatusCode.BadGateway);
            }

            return Response<bool>.Success(true, "Payment refunded successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while refunding payment with id: {Id}", id);
            return Response<bool>.Fail("Failed to refund payment.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeletePaymentAsync(Guid id)
    {
        try
        {
            var payment = await paymentRepository.GetByIdAsync(id);
            if (payment == null)
                return Response<bool>.Fail("Payment not found.", HttpStatusCode.NotFound);

            await paymentRepository.DeleteAsync(payment);

            return Response<bool>.Success(true, "Payment deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting payment with id: {Id}", id);
            return Response<bool>.Fail("Failed to delete payment.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<decimal>> GetTotalRevenueAsync()
    {
        try
        {
            var revenue = await paymentRepository.GetTotalRevenueAsync();

            return Response<decimal>.Success(revenue, "Total revenue retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting total revenue");
            return Response<decimal>.Fail("Failed to retrieve total revenue.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<decimal>> GetRevenueByStadiumAsync(Guid stadiumId)
    {
        try
        {
            var revenue = await paymentRepository.GetRevenueByStadiumIdAsync(stadiumId);

            return Response<decimal>.Success(revenue, "Stadium revenue retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting revenue for stadium: {StadiumId}", stadiumId);
            return Response<decimal>.Fail("Failed to retrieve stadium revenue.", HttpStatusCode.InternalServerError);
        }
    }
}