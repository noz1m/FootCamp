using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Seeds;

/// <summary>
/// Начальные админ и менеджер. Пароли — ТОЛЬКО из конфигурации (user-secrets / переменные окружения):
///   Seed:AdminPassword, Seed:ManagerPassword (необязательно: Seed:AdminEmail, Seed:ManagerEmail).
/// Сид выполняется при каждом старте во всех окружениях, поэтому пароль из исходников дал бы любому,
/// кто видит репозиторий, вход администратором в свежую продакшен-базу. Нет пароля — пользователь не создаётся.
/// </summary>
public class DefaultUsers
{
    public static async Task SeedUsersAsync(UserManager<ApplicationUser> userManager, IConfiguration configuration, ILogger logger)
    {
        // ===== ADMIN =====
        var adminEmail = configuration["Seed:AdminEmail"] ?? "nozimqoziev@gmail.com";
        if (await userManager.FindByEmailAsync(adminEmail) == null)
            await CreateAsync(userManager, logger, adminEmail, adminEmail, "Nozim Admin", "Admin", configuration["Seed:AdminPassword"], "Seed:AdminPassword");

        // ===== MANAGER =====
        // Email и UserName менеджера отличаются — ищем по обоим, иначе при каждом запуске создаётся дубликат
        var managerEmail = configuration["Seed:ManagerEmail"] ?? "nozimcsgo@gmail.com";
        var managerUserName = configuration["Seed:ManagerEmail"] ?? "nozimqcsgo@gmail.com";
        var manager = await userManager.FindByEmailAsync(managerEmail) ?? await userManager.FindByNameAsync(managerUserName);
        if (manager == null)
            await CreateAsync(userManager, logger, managerEmail, managerUserName, "Nozim Manager", "Manager", configuration["Seed:ManagerPassword"], "Seed:ManagerPassword");
    }

    private static async Task CreateAsync(UserManager<ApplicationUser> userManager, ILogger logger,
        string email, string userName, string fullName, string role, string? password, string settingName)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("{Setting} is not configured — seed user {Email} ({Role}) was not created.", settingName, email, role);
            return;
        }

        var user = new ApplicationUser
        {
            UserName = userName,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
            PhoneNumberConfirmed = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(user, role);
        else
            logger.LogError("Seed user {Email} was not created: {Errors}", email,
                string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
