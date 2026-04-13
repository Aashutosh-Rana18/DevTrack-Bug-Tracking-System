using DevTrack.Application.DTOs;
using System.Threading.Tasks;

namespace DevTrack.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
}
