using DevTrack.Domain.Entities;
using System.Threading.Tasks;

namespace DevTrack.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetUserByEmailAsync(string email);
    Task<User?> GetUserByIdAsync(int id);
    Task AddUserAsync(User user);
    Task AddRoleToUserAsync(int userId, string roleName);
}
