using Domain.Entities;

namespace Domain.DTOs.PaymentDTOs;

public class GetPaymentDTOs
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public string UserId { get; set; } = null!;
    public string UserFullName { get; set; } = null!;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = null!;
    public string? TransactionId { get; set; }
    public string? CheckoutUrl { get; set; } // страница оплаты шлюза (только в ответе на создание; в песочнице — null)
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public decimal? RefundedAmount { get; set; }
    public string? RefundTransactionId { get; set; }
    public DateTime? RefundedAt { get; set; }
}
