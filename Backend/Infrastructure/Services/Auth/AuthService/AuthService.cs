using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using Domain.ApiResponse;
using Domain.DTOs.AuthDTOs;
using Infrastructure.Services.Auth.AuthInterface;
using Infrastructure.Services.Email.EmailInterface;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using System.Net;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Auth.AuthService;

public class AuthService(
    UserManager<ApplicationUser> userManager,
    IConfiguration configuration,
    IHttpContextAccessor httpContextAccessor,
    IEmailService emailService,
    ILogger<AuthService> logger) : IAuthService
{
    private const int AccessTokenHours = 1;
    private const int RefreshTokenDays = 7;

    // Auth:RequireEmailConfirmation = true — вход только после подтверждения email (нужен рабочий SMTP)
    private bool RequireEmailConfirmation => configuration.GetValue("Auth:RequireEmailConfirmation", false);

    // Отправка письма не должна ломать регистрацию: при ошибке SMTP пользователь может запросить письмо повторно
    private async Task<bool> TrySendConfirmationEmailAsync(ApplicationUser user)
    {
        try
        {
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            await emailService.SendEmailConfirmationTokenAsync(user.Email!, token);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send confirmation email to {Email}", user.Email);
            return false;
        }
    }

    private async Task<string> GenerateJwtTokenAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? string.Empty),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var keyValue = configuration["Jwt:Key"];
        if (string.IsNullOrEmpty(keyValue))
            throw new InvalidOperationException("JWT key is not configured in appsettings.json");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyValue));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(AccessTokenHours),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // Выдаёт пару access + refresh токенов и сохраняет refresh токен пользователю (ротация)
    private async Task<TokenDTOs> IssueTokensAsync(ApplicationUser user)
    {
        var accessToken = await GenerateJwtTokenAsync(user);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var refreshExpires = DateTime.UtcNow.AddDays(RefreshTokenDays);

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTime = refreshExpires;
        user.LastLoginAt = DateTime.UtcNow;
        await userManager.UpdateAsync(user);

        return new TokenDTOs
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            AccessTokenExpiresAt = DateTime.UtcNow.AddHours(AccessTokenHours),
            RefreshTokenExpiresAt = refreshExpires
        };
    }

    public async Task<Response<IdentityResult>> RegisterAsync(RegisterDTOs registerDTOs)
    {
        var existingUser = await userManager.FindByEmailAsync(registerDTOs.Email);
        if (existingUser != null)
            return Response<IdentityResult>.Fail("User with this email already exists.", HttpStatusCode.Conflict);

        var user = new ApplicationUser
        {
            UserName = registerDTOs.Email,
            Email = registerDTOs.Email,
            PhoneNumber = registerDTOs.PhoneNumber,
            FullName = registerDTOs.FullName,
            CreatedAt = DateTime.UtcNow,
            // Если подтверждение выключено (dev без SMTP) — считаем email подтверждённым сразу
            EmailConfirmed = !RequireEmailConfirmation
        };

        var result = await userManager.CreateAsync(user, registerDTOs.Password);
        if (!result.Succeeded)
            return Response<IdentityResult>.Fail(
                string.Join(", ", result.Errors.Select(e => e.Description)),
                HttpStatusCode.BadRequest);

        // Роль выбирается при регистрации: User или Manager (владелец стадиона). Admin — только через админку.
        var role = registerDTOs.Role is "Manager" ? "Manager" : "User";
        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
            return Response<IdentityResult>.Fail(
                "User created but failed to assign role.",
                HttpStatusCode.InternalServerError);

        if (!RequireEmailConfirmation)
            return Response<IdentityResult>.Success(result, "User registered successfully.");

        var sent = await TrySendConfirmationEmailAsync(user);
        return Response<IdentityResult>.Success(result, sent
            ? "User registered successfully. Please check your email to confirm your account."
            : "User registered successfully, but the confirmation email could not be sent. Use resend-confirmation.");
    }

    public async Task<Response<TokenDTOs>> LoginAsync(LoginDTOs loginDTOs)
    {
        var user = await userManager.FindByEmailAsync(loginDTOs.Email);
        if (user == null)
            return Response<TokenDTOs>.Fail("Invalid email or password.", HttpStatusCode.Unauthorized);

        var validPassword = await userManager.CheckPasswordAsync(user, loginDTOs.Password);
        if (!validPassword)
            return Response<TokenDTOs>.Fail("Invalid email or password.", HttpStatusCode.Unauthorized);

        // Заблокированный администратором пользователь не может войти
        if (!user.IsActive)
            return Response<TokenDTOs>.Fail("Your account has been blocked. Please contact support.", HttpStatusCode.Forbidden);

        if (RequireEmailConfirmation && !user.EmailConfirmed)
            return Response<TokenDTOs>.Fail("Please confirm your email before logging in.", HttpStatusCode.Forbidden);

        var tokens = await IssueTokensAsync(user);
        return Response<TokenDTOs>.Success(tokens, "Login successful.");
    }

    public async Task<Response<TokenDTOs>> RefreshTokenAsync(RefreshTokenDTOs refreshTokenDTOs)
    {
        if (string.IsNullOrEmpty(refreshTokenDTOs.RefreshToken))
            return Response<TokenDTOs>.Fail("Invalid or expired refresh token.", HttpStatusCode.Unauthorized);

        var user = await userManager.Users
            .FirstOrDefaultAsync(u => u.RefreshToken == refreshTokenDTOs.RefreshToken);

        if (user == null || user.RefreshTokenExpiryTime == null || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
            return Response<TokenDTOs>.Fail("Invalid or expired refresh token.", HttpStatusCode.Unauthorized);

        if (!user.IsActive)
            return Response<TokenDTOs>.Fail("Your account has been blocked. Please contact support.", HttpStatusCode.Forbidden);

        var tokens = await IssueTokensAsync(user);
        return Response<TokenDTOs>.Success(tokens, "Token refreshed successfully.");
    }

    public async Task<Response<bool>> ChangePasswordAsync(PasswordChangeDTOs passwordChangeDTOs)
    {
        var userEmail = httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(userEmail))
            return Response<bool>.Fail("User email not found in claims.", HttpStatusCode.Unauthorized);

        var user = await userManager.FindByEmailAsync(userEmail);
        if (user == null)
            return Response<bool>.Fail("User not found.", HttpStatusCode.NotFound);

        var result = await userManager.ChangePasswordAsync(
            user, passwordChangeDTOs.OldPassword, passwordChangeDTOs.NewPassword);

        return result.Succeeded
            ? Response<bool>.Success(true, "Password changed successfully.")
            : Response<bool>.Fail(
                string.Join(", ", result.Errors.Select(e => e.Description)),
                HttpStatusCode.BadRequest);
    }

    // Выход: отзываем refresh-токен на сервере, чтобы украденная копия стала бесполезной
    public async Task<Response<bool>> LogoutAsync(string? refreshToken)
    {
        if (!string.IsNullOrEmpty(refreshToken))
        {
            var user = await userManager.Users.FirstOrDefaultAsync(u => u.RefreshToken == refreshToken);
            if (user != null)
            {
                user.RefreshToken = null;
                user.RefreshTokenExpiryTime = null;
                await userManager.UpdateAsync(user);
            }
        }

        return Response<bool>.Success(true, "Logged out.");
    }

    public async Task<Response<bool>> RequestPasswordResetAsync(string email)
    {
        // Одинаковый ответ для существующих и несуществующих email — чтобы нельзя было перебором узнать, кто зарегистрирован
        const string message = "If the email exists, a reset token has been sent.";

        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
            return Response<bool>.Success(true, message);

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        await emailService.SendResetPasswordTokenToEmailAsync(email, token);

        return Response<bool>.Success(true, message);
    }

    public async Task<Response<bool>> ConfirmEmailAsync(ConfirmEmailDTOs dto)
    {
        var user = await userManager.FindByEmailAsync(dto.Email);
        if (user == null)
            return Response<bool>.Fail("Invalid confirmation token or email.", HttpStatusCode.BadRequest);

        if (user.EmailConfirmed)
            return Response<bool>.Success(true, "Email is already confirmed.");

        var result = await userManager.ConfirmEmailAsync(user, dto.Token);
        return result.Succeeded
            ? Response<bool>.Success(true, "Email confirmed successfully. You can now log in.")
            : Response<bool>.Fail("Invalid or expired confirmation token.", HttpStatusCode.BadRequest);
    }

    public async Task<Response<bool>> ResendEmailConfirmationAsync(string email)
    {
        const string message = "If the account exists and is not confirmed, a confirmation email has been sent.";

        var user = await userManager.FindByEmailAsync(email);
        if (user == null || user.EmailConfirmed)
            return Response<bool>.Success(true, message);

        if (!await TrySendConfirmationEmailAsync(user))
            return Response<bool>.Fail("Failed to send confirmation email. Please try again later.", HttpStatusCode.ServiceUnavailable);

        return Response<bool>.Success(true, message);
    }

    public async Task<Response<bool>> ResetAsync(ResetDTOs resetDTOs)
    {
        var user = await userManager.FindByEmailAsync(resetDTOs.Email);
        if (user == null)
            return Response<bool>.Fail("Invalid reset token or email.", HttpStatusCode.BadRequest);

        var result = await userManager.ResetPasswordAsync(
            user, resetDTOs.Token, resetDTOs.NewPassword);

        return result.Succeeded
            ? Response<bool>.Success(true, "Password has been reset successfully.")
            : Response<bool>.Fail(
                string.Join(", ", result.Errors.Select(e => e.Description)),
                HttpStatusCode.BadRequest);
    }
}