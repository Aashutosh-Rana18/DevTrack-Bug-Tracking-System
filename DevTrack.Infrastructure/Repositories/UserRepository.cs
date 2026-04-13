using DevTrack.Application.Interfaces;
using DevTrack.Domain.Entities;
using DevTrack.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace DevTrack.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly DevTrackDbContext _context;

    public UserRepository(DevTrackDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        return await _context.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<User?> GetUserByIdAsync(int id)
    {
        return await _context.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task AddUserAsync(User user)
    {
        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
    }

    public async Task AddRoleToUserAsync(int userId, string roleName)
    {
        var user = await _context.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == userId);
        var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
        
        if (user != null && role != null)
        {
            user.Roles.Add(role);
            await _context.SaveChangesAsync();
        }
    }
}
