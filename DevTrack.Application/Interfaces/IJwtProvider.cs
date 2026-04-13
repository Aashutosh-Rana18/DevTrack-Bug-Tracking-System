using DevTrack.Domain.Entities;

namespace DevTrack.Application.Interfaces;

public interface IJwtProvider
{
    string GenerateToken(User user);
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
}
