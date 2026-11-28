using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Domain.DTOs.AuthDTOs;
using Domain.Entities;
using Infrastructure.Services.Auth.AuthService;
using Infrastructure.Services.Email.EmailInterface;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Tests.TestSupport;

namespace Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> userManager;
    private readonly Mock<IEmailService> email = new();
    private readonly ApplicationUser existing = new()
    {
        Id = "u1", Email = "player@test.uz", UserName = "player@test.uz", FullName = "Player", IsActive = true, EmailConfirmed = true
    };

    private ApplicationUser? createdUser;

    public AuthServiceTests()
    {
        userManager = new Mock<UserManager<ApplicationUser>>(
            Mock.Of<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);

        userManager.Setup(m => m.FindByEmailAsync("player@test.uz")).ReturnsAsync(existing);
        userManager.Setup(m => m.CheckPasswordAsync(existing, "Pass@123")).ReturnsAsync(true);
        userManager.Setup(m => m.GetRolesAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(["User"]);
        userManager.Setup(m => m.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .Callback<ApplicationUser, string>((u, _) => createdUser = u)
            .ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>())).ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.GenerateEmailConfirmationTokenAsync(It.IsAny<ApplicationUser>())).ReturnsAsync("confirm-token");
        userManager.Setup(m => m.GeneratePasswordResetTokenAsync(It.IsAny<ApplicationUser>())).ReturnsAsync("reset-token");
    }

    private AuthService CreateService(bool requireEmailConfirmation = false)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "unit-test-signing-key-that-is-long-enough-123456",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience",
                ["Auth:RequireEmailConfirmation"] = requireEmailConfirmation.ToString()
            })
            .Build();

        return new AuthService(userManager.Object, configuration, TestFactory.HttpContextFor(null),
            email.Object, NullLogger<AuthService>.Instance);
    }

    private static RegisterDTOs Register(string email = "new@test.uz", string role = "User") => new()
    {
        FullName = "New Player", Email = email, Password = "Pass@123", PhoneNumber = "+998901112233", Role = role
    };

    // ---------- Регистрация ----------

    [Theory]
    [InlineData("User", "User")]
    [InlineData("Manager", "Manager")]
    [InlineData("Admin", "User")] // админа через регистрацию создать нельзя
    public async Task Register_AssignsAllowedRole(string requested, string expected)
    {
        var result = await CreateService().RegisterAsync(Register(role: requested));

        Assert.True(result.IsSuccess, result.Message);
        userManager.Verify(m => m.AddToRoleAsync(createdUser!, expected), Times.Once);
    }

    [Fact]
    public async Task Register_ExistingEmail_ReturnsConflict()
    {
        var result = await CreateService().RegisterAsync(Register(email: "player@test.uz"));

        Assert.Equal(409, result.StatusCode);
        userManager.Verify(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Register_IdentityError_ReturnsBadRequestWithDescription()
    {
        userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Password too weak" }));

        var result = await CreateService().RegisterAsync(Register());

        Assert.Equal(400, result.StatusCode);
        Assert.Contains("Password too weak", result.Message);
    }

    [Fact]
    public async Task Register_ConfirmationDisabled_EmailConfirmedImmediately_NoEmailSent()
    {
        await CreateService(requireEmailConfirmation: false).RegisterAsync(Register());

        Assert.True(createdUser!.EmailConfirmed);
        email.Verify(e => e.SendEmailConfirmationTokenAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Register_ConfirmationEnabled_SendsConfirmationEmail()
    {
        var result = await CreateService(requireEmailConfirmation: true).RegisterAsync(Register());

        Assert.True(result.IsSuccess, result.Message);
        Assert.False(createdUser!.EmailConfirmed);
        email.Verify(e => e.SendEmailConfirmationTokenAsync("new@test.uz", "confirm-token"), Times.Once);
    }

    [Fact]
    public async Task Register_SmtpFails_RegistrationStillSucceeds()
    {
        email.Setup(e => e.SendEmailConfirmationTokenAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("SMTP down"));

        var result = await CreateService(requireEmailConfirmation: true).RegisterAsync(Register());

        Assert.True(result.IsSuccess, result.Message);
        Assert.Contains("could not be sent", result.Message);
    }

    // ---------- Вход ----------

    [Fact]
    public async Task Login_ValidCredentials_ReturnsJwtWithUserIdAndRole()
    {
        var result = await CreateService().LoginAsync(new LoginDTOs { Email = "player@test.uz", Password = "Pass@123" });

        Assert.True(result.IsSuccess, result.Message);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Data!.AccessToken);
        Assert.Equal("u1", jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "User");
        Assert.Equal("test-issuer", jwt.Issuer);
        Assert.False(string.IsNullOrEmpty(result.Data.RefreshToken));
        Assert.Equal(result.Data.RefreshToken, existing.RefreshToken); // refresh токен сохранён пользователю
    }

    [Fact]
    public async Task Login_EachTimeIssuesNewRefreshToken()
    {
        var service = CreateService();
        var first = (await service.LoginAsync(new LoginDTOs { Email = "player@test.uz", Password = "Pass@123" })).Data!.RefreshToken;
        var second = (await service.LoginAsync(new LoginDTOs { Email = "player@test.uz", Password = "Pass@123" })).Data!.RefreshToken;

        Assert.NotEqual(first, second);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        var result = await CreateService().LoginAsync(new LoginDTOs { Email = "player@test.uz", Password = "wrong" });

        Assert.Equal(401, result.StatusCode);
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsSameMessageAsWrongPassword()
    {
        var unknown = await CreateService().LoginAsync(new LoginDTOs { Email = "ghost@test.uz", Password = "Pass@123" });
        var wrong = await CreateService().LoginAsync(new LoginDTOs { Email = "player@test.uz", Password = "wrong" });

        Assert.Equal(401, unknown.StatusCode);
        Assert.Equal(wrong.Message, unknown.Message);
    }

    [Fact]
    public async Task Login_BlockedUser_IsForbidden()
    {
        existing.IsActive = false;

        var result = await CreateService().LoginAsync(new LoginDTOs { Email = "player@test.uz", Password = "Pass@123" });

        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task Login_UnconfirmedEmail_ForbiddenOnlyWhenConfirmationRequired()
    {
        existing.EmailConfirmed = false;
        var login = new LoginDTOs { Email = "player@test.uz", Password = "Pass@123" };

        Assert.Equal(403, (await CreateService(requireEmailConfirmation: true).LoginAsync(login)).StatusCode);
        Assert.True((await CreateService(requireEmailConfirmation: false).LoginAsync(login)).IsSuccess);
    }

    // ---------- Подтверждение email ----------

    [Fact]
    public async Task ConfirmEmail_ValidToken_Succeeds()
    {
        existing.EmailConfirmed = false;
        userManager.Setup(m => m.ConfirmEmailAsync(existing, "good")).ReturnsAsync(IdentityResult.Success);

        var result = await CreateService().ConfirmEmailAsync(new ConfirmEmailDTOs { Email = "player@test.uz", Token = "good" });

        Assert.True(result.IsSuccess, result.Message);
    }

    [Fact]
    public async Task ConfirmEmail_InvalidToken_ReturnsBadRequest()
    {
        existing.EmailConfirmed = false;
        userManager.Setup(m => m.ConfirmEmailAsync(existing, It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Invalid token." }));

        var result = await CreateService().ConfirmEmailAsync(new ConfirmEmailDTOs { Email = "player@test.uz", Token = "bad" });

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task ConfirmEmail_AlreadyConfirmed_IsIdempotent()
    {
        var result = await CreateService().ConfirmEmailAsync(new ConfirmEmailDTOs { Email = "player@test.uz", Token = "any" });

        Assert.True(result.IsSuccess, result.Message);
        userManager.Verify(m => m.ConfirmEmailAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ResendConfirmation_DoesNotRevealWhetherAccountExists()
    {
        var unknown = await CreateService().ResendEmailConfirmationAsync("ghost@test.uz");
        var confirmed = await CreateService().ResendEmailConfirmationAsync("player@test.uz");

        Assert.True(unknown.IsSuccess);
        Assert.Equal(unknown.Message, confirmed.Message);
        email.Verify(e => e.SendEmailConfirmationTokenAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    // ---------- Сброс пароля ----------

    [Fact]
    public async Task ForgotPassword_SameResponseForExistingAndUnknownEmail()
    {
        var known = await CreateService().RequestPasswordResetAsync("player@test.uz");
        var unknown = await CreateService().RequestPasswordResetAsync("ghost@test.uz");

        Assert.Equal(known.Message, unknown.Message);
        Assert.Equal(known.StatusCode, unknown.StatusCode);
        email.Verify(e => e.SendResetPasswordTokenToEmailAsync("player@test.uz", "reset-token"), Times.Once);
        email.Verify(e => e.SendResetPasswordTokenToEmailAsync("ghost@test.uz", It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ResetPassword_UnknownEmail_ReturnsBadRequest()
    {
        var result = await CreateService().ResetAsync(new ResetDTOs { Email = "ghost@test.uz", Token = "t", NewPassword = "New@1234" });

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_ValidToken_Succeeds()
    {
        userManager.Setup(m => m.ResetPasswordAsync(existing, "reset-token", "New@1234")).ReturnsAsync(IdentityResult.Success);

        var result = await CreateService().ResetAsync(new ResetDTOs { Email = "player@test.uz", Token = "reset-token", NewPassword = "New@1234" });

        Assert.True(result.IsSuccess, result.Message);
    }
}
