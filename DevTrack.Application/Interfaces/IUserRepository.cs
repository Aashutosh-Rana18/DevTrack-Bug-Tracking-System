using DevTrack.Application.DTOs;
using DevTrack.Domain.Entities;

namespace DevTrack.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetUserByEmailAsync(string email);
    Task<User?> GetUserByIdAsync(int id);
    Task AddUserAsync(User user);
    Task<List<Account>> ListAsync();
    Task RevokeAsync(int id, string? role = null);
}
