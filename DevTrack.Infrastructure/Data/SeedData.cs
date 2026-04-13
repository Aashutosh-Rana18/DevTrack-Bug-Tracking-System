using System.ComponentModel.DataAnnotations;
using System.Text;
using DevTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace DevTrack.Infrastructure.Data;

public static class SeedData
{
    public static async Task InitializeAsync(DevTrackDbContext db, IConfiguration config)
    {
        var email = config["Bootstrap:Email"]?.Trim().ToLowerInvariant();
        var password = config["Bootstrap:Password"];
        bool requested = !string.IsNullOrEmpty(email) || !string.IsNullOrEmpty(password);
        if (requested && (string.IsNullOrEmpty(email) || email.Length > 254 ||
            !new EmailAddressAttribute().IsValid(email) || string.IsNullOrWhiteSpace(password) ||
            password.Length < 12 || password.Contains('\0') || Encoding.UTF8.GetByteCount(password) > 72))
            throw new InvalidOperationException("Supply both a valid bootstrap email and a strong password.");

        await db.Database.MigrateAsync();
        if (await db.Users.AnyAsync(u => u.Roles.Any(r => r.Name == "Admin"))) return;
        if (!requested || await db.Users.AnyAsync(u => u.Email == email))
            throw new InvalidOperationException("Initial bootstrap needs an unused email and password.");

        db.Users.Add(new User
        {
            Name = "System Admin", Email = email!,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password!),
            Roles = [await db.Roles.SingleAsync(r => r.Name == "Admin")]
        });
        await db.SaveChangesAsync();
    }
}
