using Domain.DTOs.AuthDTOs;
using Infrastructure.Services.Auth.AuthInterface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace WebApi.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public class AuthController(
    IAuthService authService,
    IWebHostEnvironment environment,
    ILogger<AuthController> logger) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDTOs dto)
    {
        logger.LogInformation("Register attempt for email: {Email}", dto.Email);
        var result = await authService.RegisterAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    // Веб-клиент: заголовок X-Auth-Mode: cookie — refresh-токен кладётся в httpOnly cookie и не возвращается в теле,
    // поэтому JavaScript (и XSS) не может его прочитать. Мобильные клиенты работают как раньше (токен в теле).
    private const string RefreshCookie = "fc_refresh";
    private const string RefreshCookiePath = "/api/auth";

    private bool CookieMode =>
        string.Equals(Request.Headers["X-Auth-Mode"], "cookie", StringComparison.OrdinalIgnoreCase);

    private IActionResult TokenResult(Domain.ApiResponse.Response<TokenDTOs> result)
    {
        if (!result.IsSuccess || result.Data == null || !CookieMode)
            return StatusCode(result.StatusCode, result);

        Response.Cookies.Append(RefreshCookie, result.Data.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps || !environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Path = RefreshCookiePath,
            Expires = result.Data.RefreshTokenExpiresAt
        });

        var body = new TokenDTOs
        {
            AccessToken = result.Data.AccessToken,
            RefreshToken = string.Empty,
            AccessTokenExpiresAt = result.Data.AccessTokenExpiresAt,
            RefreshTokenExpiresAt = result.Data.RefreshTokenExpiresAt
        };
        return StatusCode(result.StatusCode, Domain.ApiResponse.Response<TokenDTOs>.Success(body, result.Message));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDTOs dto)
    {
        logger.LogInformation("Login attempt for email: {Email}", dto.Email);
        var result = await authService.LoginAsync(dto);
        return TokenResult(result);
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken(
        [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] RefreshTokenDTOs? dto)
    {
        logger.LogInformation("Refresh token request");
        var token = string.IsNullOrEmpty(dto?.RefreshToken) ? Request.Cookies[RefreshCookie] : dto.RefreshToken;
        var result = await authService.RefreshTokenAsync(new RefreshTokenDTOs { RefreshToken = token });

        if (!result.IsSuccess && CookieMode)
            Response.Cookies.Delete(RefreshCookie, new CookieOptions { Path = RefreshCookiePath });

        return TokenResult(result);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] RefreshTokenDTOs? dto)
    {
        var token = string.IsNullOrEmpty(dto?.RefreshToken) ? Request.Cookies[RefreshCookie] : dto.RefreshToken;
        var result = await authService.LogoutAsync(token);
        Response.Cookies.Delete(RefreshCookie, new CookieOptions { Path = RefreshCookiePath });
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromQuery] string email)
    {
        logger.LogInformation("Password reset request for email: {Email}", email);
        var result = await authService.RequestPasswordResetAsync(email);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetDTOs dto)
    {
        logger.LogInformation("Password reset for email: {Email}", dto.Email);
        var result = await authService.ResetAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailDTOs dto)
    {
        logger.LogInformation("Email confirmation for: {Email}", dto.Email);
        var result = await authService.ConfirmEmailAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("resend-confirmation")]
    public async Task<IActionResult> ResendConfirmation([FromQuery] string email)
    {
        logger.LogInformation("Resend email confirmation for: {Email}", email);
        var result = await authService.ResendEmailConfirmationAsync(email);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] PasswordChangeDTOs dto)
    {
        logger.LogInformation("Change password request");
        var result = await authService.ChangePasswordAsync(dto);
        return StatusCode(result.StatusCode, result);
    }
}