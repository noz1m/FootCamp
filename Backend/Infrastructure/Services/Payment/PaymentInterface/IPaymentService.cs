using Domain.Filter;
using Domain.Pagination;
using Domain.ApiResponse;
using Domain.DTOs.PaymentDTOs;

namespace Infrastructure.Payments.Interfaces;

public interface IPaymentService
{
    Task<PagedResponse<GetPaymentDTOs>> GetAllPaymentsAsync(PaymentFilter filter);
    Task<Response<GetPaymentDTOs>> GetPaymentByIdAsync(Guid id);
    Task<PagedResponse<GetPaymentDTOs>> GetMyPaymentsAsync(ValidFilter page);
    Task<Response<List<GetPaymentDTOs>>> GetPaymentsByBookingIdAsync(Guid bookingId);
    Task<PagedResponse<GetPaymentDTOs>> GetPaymentsByStatusAsync(string status, ValidFilter page);
    Task<Response<GetPaymentDTOs>> CreatePaymentAsync(CreatePaymentDTOs dto);
    Task<Response<GetPaymentDTOs>> ConfirmPaymentAsync(ConfirmPaymentDTOs dto);
    Task<Response<bool>> HandleWebhookAsync(string payload, string? signature);
    Task<Response<GetPaymentDTOs>> UpdatePaymentAsync(Guid id, UpdatePaymentDTOs dto);
    Task<Response<bool>> ProcessPaymentAsync(Guid id);
    Task<Response<bool>> RefundPaymentAsync(Guid id);
    Task<Response<bool>> DeletePaymentAsync(Guid id);
    Task<Response<decimal>> GetTotalRevenueAsync();
    Task<Response<decimal>> GetRevenueByStadiumAsync(Guid stadiumId);
}