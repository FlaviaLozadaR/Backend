using EcommerceUpsa.Domain.Entities;
using EcommerceUpsa.Domain.Enums;
using EcommerceUpsa.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace EcommerceUpsa.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, PasswordHasher hasher)
    {
        await db.Database.EnsureCreatedAsync();

        if (!await db.Users.AnyAsync(u => u.Role == Role.Admin))
        {
            var admin = new User
            {
                Email = "admin@ecommerceupsa.local",
                PasswordHash = hasher.Hash("Admin123!"),
                Role = Role.Admin,
                Active = true
            };
            db.Users.Add(admin);
            await db.SaveChangesAsync();
        }
    }
}