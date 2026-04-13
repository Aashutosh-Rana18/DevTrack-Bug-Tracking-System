using System.Security.Claims;
using DevTrack.Application.DTOs;
using DevTrack.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevTrack.API.Controllers;

[ApiController, Route("api/[controller]")]
public class AuthController(IAuthService auth, IUserRepository users) : ControllerBase
{
    private int Actor => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request) =>
        CreatedAtAction(nameof(Me), await auth.RegisterAsync(request));

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request) => Ok(await auth.LoginAsync(request));

    [HttpGet("me"), Authorize]
    public async Task<IActionResult> Me()
    {
        var u = await users.GetUserByIdAsync(Actor);
        return u == null ? Unauthorized() : Ok(new Account(u.Id, u.Name, u.Email, u.Roles.Single().Name));
    }

    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout()
    {
        await users.RevokeAsync(Actor);
        return NoContent();
    }

    [HttpGet("/api/users"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> List() => Ok(await users.ListAsync());

    [HttpPut("/api/users/{id:int}/role"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> ChangeRole(int id, RoleRequest input)
    {
        if (Actor == id || input.Role is not ("Tester" or "Developer" or "Admin")) return BadRequest();
        await users.RevokeAsync(id, input.Role);
        return NoContent();
    }
}
