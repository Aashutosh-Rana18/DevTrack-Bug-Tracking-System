using System.Security.Claims;
using DevTrack.Application.DTOs;
using DevTrack.Application.Interfaces;
using DevTrack.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevTrack.API.Controllers;

[ApiController, Authorize, Route("api/bugs/{id:int}/comments")]
public class CommentsController(IBugRepository bugs) : ControllerBase
{
    private Actor Caller => new(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
        User.FindFirstValue(ClaimTypes.Role)!);

    [HttpGet]
    public async Task<IActionResult> List(int id)
    {
        await bugs.GetAsync(Caller, id);
        return Ok(await bugs.CommentsAsync(id));
    }

    [HttpPost]
    public async Task<IActionResult> Create(int id, CommentRequest input)
    {
        var bug = await bugs.GetAsync(Caller, id);
        var comment = new Comment { BugId = id, UserId = Caller.Id, Text = input.Text };
        bugs.AddComment(comment);
        await bugs.SaveAsync(bug, Caller, "Added comment");
        return CreatedAtAction(nameof(List), new { id }, new { comment.Id });
    }

    [HttpPut("{commentId:int}")]
    public async Task<IActionResult> Edit(int id, int commentId, CommentRequest input)
    {
        var bug = await bugs.GetAsync(Caller, id);
        var comment = await bugs.GetCommentAsync(id, commentId, Caller.Id);
        comment.Text = input.Text;
        await bugs.SaveAsync(bug, Caller, "Edited comment");
        return NoContent();
    }

    [HttpDelete("{commentId:int}")]
    public async Task<IActionResult> Delete(int id, int commentId)
    {
        var bug = await bugs.GetAsync(Caller, id);
        var comment = await bugs.GetCommentAsync(id, commentId, Caller.Id);
        bugs.RemoveComment(comment);
        await bugs.SaveAsync(bug, Caller, "Deleted comment");
        return NoContent();
    }
}
