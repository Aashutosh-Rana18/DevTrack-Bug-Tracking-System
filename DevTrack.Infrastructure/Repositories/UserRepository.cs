using DevTrack.Application.DTOs;
using DevTrack.Application.Interfaces;
using DevTrack.Application.Services;
using DevTrack.Domain.Entities;
using DevTrack.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DevTrack.Infrastructure.Repositories;

public class UserRepository(DevTrackDbContext db) : IUserRepository
{
    public Task<User?> GetUserByEmailAsync(string email) =>
        db.Users.Include(u => u.Roles).SingleOrDefaultAsync(u => u.Email == email.ToLowerInvariant());

    public Task<User?> GetUserByIdAsync(int id) =>
        db.Users.Include(u => u.Roles).SingleOrDefaultAsync(u => u.Id == id);

    public async Task AddUserAsync(User user)
    {
        user.Roles.Add(await db.Roles.SingleAsync(r => r.Name == "Developer"));
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }

    public Task<List<Account>> ListAsync() => db.Users.OrderBy(u => u.Id)
        .Select(u => new Account(u.Id, u.Name, u.Email, u.Roles.Select(r => r.Name).Single())).ToListAsync();

    public async Task RevokeAsync(int id, string? role = null)
    {
        var user = await GetUserByIdAsync(id) ?? throw new RequestError(404, "User not found.");
        if (role != null)
        {
            if (role != "Developer" && await db.Bugs.AnyAsync(b => b.AssignedToId == id))
                throw new RequestError(409, "Reassign this developer's bugs first.");
            user.Roles.Clear();
            user.Roles.Add(await db.Roles.SingleAsync(r => r.Name == role));
        }
        user.SessionId = Guid.NewGuid();
        await db.SaveChangesAsync();
    }
}
