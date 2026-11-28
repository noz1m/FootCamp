namespace Infrastructure.Services.Email.EmailInterface;

public interface IEmailService
{
    Task SendResetPasswordTokenToEmailAsync(string email, string token);
    Task SendEmailConfirmationTokenAsync(string email, string token);
    Task SendBookingReminderAsync(string email, string fullName, string stadiumName, DateTime startTime); //  метод для отправки напоминания о бронировании
    Task SendPaymentReceiptAsync(string email, string fullName, string stadiumName, decimal amount, string paymentMethod, string? transactionId, DateTime paidAt); // квитанция об оплате
    Task SendNotificationEmailAsync(string email, string fullName, string subject, string message); // общие уведомления (бронь, приглашения, отзывы, жалобы)
}