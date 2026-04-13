using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using DevTrack.Application.DTOs;
using DevTrack.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevTrack.API.Controllers;

[ApiController, Authorize, Route("api/bugs")]
public class BugController(IBugService service, IBugRepository bugs) : ControllerBase
{
    private Actor Caller => new(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
        User.FindFirstValue(ClaimTypes.Role)!);

    [HttpPost, Authorize(Roles = "Tester,Admin")]
    public async Task<IActionResult> Create(CreateBugRequest input)
    {
        var bug = await service.CreateAsync(Caller, input);
        return CreatedAtAction(nameof(Get), new { id = bug.Id }, bug);
    }

    [HttpGet]
    public async Task<IActionResult> List() => Ok(await service.ListAsync(Caller));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id) => Ok(await service.GetAsync(Caller, id));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Edit(int id, EditBugRequest input) =>
        Ok(await service.EditAsync(Caller, id, input));

    [HttpDelete("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        await service.DeleteAsync(Caller, id);
        return NoContent();
    }

    [HttpPatch("{id:int}/assign"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Assign(int id, [FromBody, Range(1, int.MaxValue)] int assignedToUserId) =>
        Ok(await service.AssignAsync(Caller, id, assignedToUserId));

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateBugStatusRequest input) =>
        Ok(await service.UpdateStatusAsync(Caller, id, input));

    [HttpGet("{id:int}/activity")]
    public async Task<IActionResult> History(int id)
    {
        await bugs.GetAsync(Caller, id);
        return Ok(await bugs.ActivityAsync(id));
    }

    [HttpGet("/api/notifications")]
    public async Task<IActionResult> Notifications() => Ok(await bugs.InboxAsync(Caller.Id));
}
