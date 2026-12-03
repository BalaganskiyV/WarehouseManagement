using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Data;
public static class DatabaseInitializer
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<User> hasher, string? adminPassword, string? analystPassword, CancellationToken ct = default)
    {
        foreach (var (name, previousName) in new (string Name, string? PreviousName)[]
                 { ("Admin", null), ("Analyst", "Manager"), ("Operator", "Clerk") })
        {
            if (await db.Roles.AnyAsync(x => x.Name == name, ct)) continue;

            var previous = previousName is null
                ? null
                : await db.Roles.SingleOrDefaultAsync(x => x.Name == previousName, ct);
            if (previous is null) db.Roles.Add(new Role { Name = name });
            else previous.Name = name;
        }
        if (!await db.Products.AnyAsync(ct)) db.Products.AddRange(
            new Product { Name = "Ноутбук ASUS", Sku = "ASUS-001", Price = 60000 },
            new Product { Name = "Мышь Logitech", Sku = "LOGI-001", Price = 1500 },
            new Product { Name = "Монитор Samsung", Sku = "SAMS-001", Price = 20000 });
        await db.SaveChangesAsync(ct);
        var analystExists = await db.Users.AnyAsync(x => x.Role.Name == "Analyst", ct);
        foreach (var item in new[]
                 {
                     (Name: "admin", Role: "Admin", Password: adminPassword),
                     (Name: "analyst", Role: "Analyst", Password: analystExists ? null : analystPassword)
                 })
        {
            if (string.IsNullOrEmpty(item.Password) || await db.Users.AnyAsync(x => x.Username == item.Name, ct)) continue;
            if (item.Password.Length < 12 || item.Password.Length > 128) throw new InvalidOperationException("Bootstrap passwords must contain 12 to 128 characters.");
            var user = new User { Username = item.Name, Email = item.Name + "@example.invalid", Role = await db.Roles.SingleAsync(x => x.Name == item.Role, ct) };
            user.PasswordHash = hasher.HashPassword(user, item.Password); db.Users.Add(user);
        }
        await db.SaveChangesAsync(ct);
    }
}
