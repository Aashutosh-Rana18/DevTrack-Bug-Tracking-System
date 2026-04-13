using DevTrack.Application.DTOs;
using DevTrack.Application.Interfaces;
using DevTrack.Domain.Entities;
using System;
using System.Threading.Tasks;

namespace DevTrack.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IJwtProvider _jwtProvider;

    public AuthService(IUserRepository userRepository, IJwtProvider jwtProvider)
    {
        _userRepository = userRepository;
        _jwtProvider = jwtProvider;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var existingUser = await _userRepository.GetUserByEmailAsync(request.Email);
        if (existingUser != null) throw new Exception("User already exists.");

        var user = new User
        {
            Name = request.Name,
            Email = request.Email,
            PasswordHash = _jwtProvider.HashPassword(request.Password)
        };

        await _userRepository.AddUserAsync(user);
        await _userRepository.AddRoleToUserAsync(user.Id, "Developer"); // Default role

        var token = _jwtProvider.GenerateToken(user);
        return new AuthResponse { Token = token, Message = "Registration successful" };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _userRepository.GetUserByEmailAsync(request.Email);
        if (user == null || !_jwtProvider.VerifyPassword(request.Password, user.PasswordHash))
            throw new Exception("Invalid credentials.");

        var token = _jwtProvider.GenerateToken(user);
        return new AuthResponse { Token = token, Message = "Login successful" };
    }
}
