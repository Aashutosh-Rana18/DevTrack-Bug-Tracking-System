using System.ComponentModel.DataAnnotations;
using System.Text;

namespace DevTrack.Application.DTOs;

public class LoginRequest : IValidatableObject
{
    [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = "";
    [Required, MaxLength(72)] public string Password { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Password.Contains('\0') || Encoding.UTF8.GetByteCount(Password) > 72 ||
            (this is RegisterRequest && Password.Length < 12))
            yield return new ValidationResult("Use 12 or more characters and at most 72 UTF-8 bytes without NUL.", [nameof(Password)]);
    }
}

public sealed class RegisterRequest : LoginRequest
{
    [Required, MaxLength(100)] public string Name { get; set; } = "";
}

public record AuthResponse(int UserId, string AccessToken, string Message)
{
    public string Token => AccessToken;
}

public record RoleRequest(string Role);
public record Account(int Id, string Name, string Email, string Role);
