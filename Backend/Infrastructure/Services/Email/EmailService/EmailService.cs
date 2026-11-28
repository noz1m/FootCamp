using System.Net;
using System.Net.Mail;
using Infrastructure.Services.Email.EmailInterface;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Email.EmailService;

public class EmailService(
    IConfiguration configuration,
    ILogger<EmailService> logger) : IEmailService
{
    private readonly string _fromEmail = "nozimqcsgo@gmail.com";

    public async Task SendResetPasswordTokenToEmailAsync(string email, string token)
    {
        try
        {
            var fromPassword = configuration["EmailSettings:Password"];
            if (string.IsNullOrEmpty(fromPassword))
            {
                logger.LogError("Email password is not configured in appsettings.json");
                throw new InvalidOperationException("Email settings are not properly configured.");
            }

            var subject = "Password Reset Request";
            var body = $@"
                <html>
                <body>
                    <h2>Password Reset Request</h2>
                    <p>You have requested to reset your password.</p>
                    <p>Please use the following token to reset your password:</p>
                    <p><strong>{token}</strong></p>
                    <p>If you did not request this, please ignore this email.</p>
                    <br>
                    <p>Best regards,<br>FootCamp Team</p>
                </body>
                </html>
            ";

            await SendEmailAsync(email, subject, body, true);
            logger.LogInformation("Password reset email sent to {Email}", email);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending password reset email to {Email}", email);
            throw;
        }
    }

    public async Task SendEmailConfirmationTokenAsync(string email, string token)
    {
        try
        {
            var fromPassword = configuration["EmailSettings:Password"];
            if (string.IsNullOrEmpty(fromPassword))
            {
                logger.LogError("Email password is not configured in appsettings.json");
                throw new InvalidOperationException("Email settings are not properly configured.");
            }

            var subject = "Confirm Your Email Address";
            var body = $@"
                <html>
                <body>
                    <h2>Welcome to FootCamp!</h2>
                    <p>Thank you for registering with us.</p>
                    <p>Please use the following token to confirm your email address:</p>
                    <p><strong>{token}</strong></p>
                    <p>If you did not create this account, please ignore this email.</p>
                    <br>
                    <p>Best regards,<br>FootCamp Team</p>
                </body>
                </html>
            ";

            await SendEmailAsync(email, subject, body, true);
            logger.LogInformation("Email confirmation sent to {Email}", email);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending email confirmation to {Email}", email);
            throw;
        }
    }

    private async Task SendEmailAsync(string toEmail, string subject, string body, bool isHtml = false)
    {
        // EmailSettings:Enabled = false — письма не отправляются, только пишутся в лог (разработка, тесты)
        if (!configuration.GetValue("EmailSettings:Enabled", true))
        {
            logger.LogInformation("Email sending is disabled. Skipped email '{Subject}' to {Email}", subject, toEmail);
            return;
        }

        var fromPassword = configuration["EmailSettings:Password"];
        
        using var smtpClient = new SmtpClient
        {
            Host = configuration["EmailSettings:SmtpServer"] ?? "smtp.gmail.com",
            Port = int.TryParse(configuration["EmailSettings:Port"], out var port) ? port : 587,
            EnableSsl = true,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(_fromEmail, fromPassword)
        };

        using var message = new MailMessage(_fromEmail, toEmail, subject, body)
        {
            IsBodyHtml = isHtml
        };

        await smtpClient.SendMailAsync(message);
    }
    public async Task SendBookingReminderAsync(string email, string fullName, string stadiumName, DateTime startTime)
{
    try
    {
        var subject = "Reminder: Your Booking Tomorrow";
        var body = $@"
            <html>
            <body>
                <h2>Booking Reminder</h2>
                <p>Hello, <strong>{fullName}</strong>!</p>
                <p>This is a reminder that you have a booking tomorrow:</p>
                <ul>
                    <li><strong>Stadium:</strong> {stadiumName}</li>
                    <li><strong>Start Time:</strong> {startTime:dd MMM yyyy, HH:mm} UTC</li>
                </ul>
                <p>Please make sure to arrive on time.</p>
                <br>
                <p>Best regards,<br>StadiumHub Team</p>
            </body>
            </html>
        ";

        await SendEmailAsync(email, subject, body, true);
        logger.LogInformation("Booking reminder sent to {Email}", email);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error sending booking reminder to {Email}", email);
        throw;
    }
}

    public async Task SendPaymentReceiptAsync(string email, string fullName, string stadiumName, decimal amount,
        string paymentMethod, string? transactionId, DateTime paidAt)
    {
        try
        {
            var subject = "Payment Receipt";
            var body = $@"
                <html>
                <body>
                    <h2>Payment Receipt</h2>
                    <p>Hello, <strong>{fullName}</strong>!</p>
                    <p>Your payment has been received successfully:</p>
                    <ul>
                        <li><strong>Venue:</strong> {stadiumName}</li>
                        <li><strong>Amount:</strong> {amount:F2}</li>
                        <li><strong>Payment Method:</strong> {paymentMethod}</li>
                        <li><strong>Transaction ID:</strong> {transactionId}</li>
                        <li><strong>Date:</strong> {paidAt:dd MMM yyyy, HH:mm} UTC</li>
                    </ul>
                    <br>
                    <p>Best regards,<br>StadiumHub Team</p>
                </body>
                </html>
            ";

            await SendEmailAsync(email, subject, body, true);
            logger.LogInformation("Payment receipt sent to {Email}", email);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending payment receipt to {Email}", email);
            throw;
        }
    }

    public async Task SendNotificationEmailAsync(string email, string fullName, string subject, string message)
    {
        try
        {
            var body = $@"
                <html>
                <body>
                    <h2>{subject}</h2>
                    <p>Hello, <strong>{fullName}</strong>!</p>
                    <p>{message}</p>
                    <br>
                    <p>Best regards,<br>StadiumHub Team</p>
                </body>
                </html>
            ";

            await SendEmailAsync(email, subject, body, true);
            logger.LogInformation("Notification email '{Subject}' sent to {Email}", subject, email);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending notification email to {Email}", email);
            throw;
        }
    }
}