using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.PaymentDTOs;

public class ConfirmPaymentDTOs
{
    [Required(ErrorMessage = "Payment ID is required.")]
    public Guid PaymentId { get; set; }

    [Required(ErrorMessage = "Transaction ID is required.")]
    public string TransactionId { get; set; } = null!;

    // Результат от платежного шлюза: true — оплачено, false — ошибка оплаты
    public bool IsSuccess { get; set; } = true;
}
