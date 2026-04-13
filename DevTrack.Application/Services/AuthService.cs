using DevTrack.Application.DTOs;
using DevTrack.Application.Interfaces;
using DevTrack.Domain.Entities;

namespace DevTrack.Application.Services;

public class AuthService(IUserRepository users, IJwtProvider tokens) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (await users.GetUserByEmailAsync(request.Email) != null)
            throw new RequestError(409, "Email already registered.");

        var user = new User
        {
            Name = request.Name.Trim(),
            Email = request.Email.ToLowerInvariant(),
            PasswordHash = tokens.HashPassword(request.Password)
        };
        await users.AddUserAsync(user);
        return new AuthResponse(user.Id, tokens.GenerateToken(user), "Registration successful");
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await users.GetUserByEmailAsync(request.Email);
        if (user == null || !tokens.VerifyPassword(request.Password, user.PasswordHash))
            throw new RequestError(401, "Invalid credentials.");
        return new AuthResponse(user.Id, tokens.GenerateToken(user), "Login successful");
    }
}
