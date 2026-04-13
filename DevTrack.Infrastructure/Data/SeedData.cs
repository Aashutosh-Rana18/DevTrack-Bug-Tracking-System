using DevTrack.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;

namespace DevTrack.Infrastructure.Data;

public static class SeedData
{
    public static void Initialize(IApplicationBuilder app)
    {
        using var scope = app.ApplicationServices.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DevTrackDbContext>();

        // We use migrate in case the DB doesn't exist
        context.Database.Migrate();

        if (!context.Roles.Any())
        {
            context.Roles.AddRange(
                new Role { Name = "Admin" },
                new Role { Name = "Developer" },
                new Role { Name = "Tester" }
            );
            context.SaveChanges();
        }

        if (!context.Users.Any(u => u.Email == "admin@devtrack.com"))
        {
            var adminRole = context.Roles.FirstOrDefault(r => r.Name == "Admin");
            var adminUser = new User
            {
                Name = "System Admin",
                Email = "admin@devtrack.com",
                // Hashed version of 'Admin123!'
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!")
            };
            
            if (adminRole != null)
            {
                adminUser.Roles.Add(adminRole);
            }

            context.Users.Add(adminUser);
            context.SaveChanges();
        }
    }
}
