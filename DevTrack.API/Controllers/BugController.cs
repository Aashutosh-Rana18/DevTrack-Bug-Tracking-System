using DevTrack.Application.DTOs;
using DevTrack.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;

namespace DevTrack.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BugController : ControllerBase
{
    private readonly IBugService _bugService;

    public BugController(IBugService bugService)
    {
        _bugService = bugService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateBug([FromBody] CreateBugRequest request)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var response = await _bugService.CreateBugAsync(userId, request);
        return CreatedAtAction(nameof(GetBugById), new { id = response.Id }, response);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllBugs()
    {
        var bugs = await _bugService.GetAllBugsAsync();
        return Ok(bugs);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetBugById(int id)
    {
        var bug = await _bugService.GetBugByIdAsync(id);
        return Ok(bug);
    }

    [Authorize(Roles = "Admin,Developer")]
    [HttpPatch("{id}/assign")]
    public async Task<IActionResult> AssignBug(int id, [FromBody] int assignedToUserId)
    {
        var response = await _bugService.AssignBugAsync(id, assignedToUserId);
        return Ok(response);
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateBugStatusRequest request)
    {
        var response = await _bugService.UpdateStatusAsync(id, request);
        return Ok(response);
    }
}
