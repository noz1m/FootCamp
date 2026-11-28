using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Seeds;

public class DefaultSportTypes
{
    public static async Task SeedSportTypesAsync(DataContext context)
    {
        var sportTypes = new List<(string Name, bool IsPhysical)>
        {
            ("football", true),
            ("volleyball", true),
            ("basketball", true),
            ("tennis", true),
            ("cybersport", false)
        };

        foreach (var (name, isPhysical) in sportTypes)
        {
            var existing = await context.SportTypes.AnyAsync(st => st.Name == name);
            if (existing)
                continue;

            await context.SportTypes.AddAsync(new SportType
            {
                Id = Guid.NewGuid(),
                Name = name,
                IsPhysical = isPhysical,
                CreatedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync();
    }
}
