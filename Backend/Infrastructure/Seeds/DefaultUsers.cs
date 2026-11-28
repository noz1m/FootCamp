using Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Seeds;

public class DefaultUsers
{
    public static async Task SeedUsersAsync(UserManager<ApplicationUser> userManager)
    {
        // ===== ADMIN =====
        var admin = await userManager.FindByEmailAsync("nozimqoziev@gmail.com");
        if (admin == null)
        {
            var adminUser = new ApplicationUser
            {
                UserName = "nozimqoziev@gmail.com",
                Email = "nozimqoziev@gmail.com",
                FullName = "Nozim Admin",
                EmailConfirmed = true,
                PhoneNumberConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(adminUser, "Nozimjanov@2005");
            if (result.Succeeded)
                await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        // ===== MANAGER =====
        // Email и UserName менеджера отличаются — ищем по обоим, иначе при каждом запуске создаётся дубликат
        var manager = await userManager.FindByEmailAsync("nozimcsgo@gmail.com")
                      ?? await userManager.FindByNameAsync("nozimqcsgo@gmail.com");
        if (manager == null)
        {
            var managerUser = new ApplicationUser
            {
                UserName = "nozimqcsgo@gmail.com",
                Email = "nozimcsgo@gmail.com",
                FullName = "Nozim Manager",
                EmailConfirmed = true,
                PhoneNumberConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(managerUser, "Nozimjanov@2005");
            if (result.Succeeded)
                await userManager.AddToRoleAsync(managerUser, "Manager");
        }
    }
}