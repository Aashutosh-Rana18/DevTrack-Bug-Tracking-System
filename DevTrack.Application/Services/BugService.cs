using DevTrack.Application.DTOs;
using DevTrack.Application.Interfaces;
using DevTrack.Domain.Entities;
using DevTrack.Domain.Enums;

namespace DevTrack.Application.Services;

public class BugService(IBugRepository bugs, IProjectRepository projects, IUserRepository users) : IBugService
{
    private static BugResponse View(Bug b) => new(b.Id, b.Title, b.Description, b.Status.ToString(),
        b.Priority.ToString(), b.ProjectId, b.CreatedById, b.AssignedToId, b.CreatedAt, b.UpdatedAt);

    public async Task<BugResponse> GetAsync(Actor actor, int id) => View(await bugs.GetAsync(actor, id));
    public async Task<IEnumerable<BugResponse>> ListAsync(Actor actor) =>
        (await bugs.ListAsync(actor)).Select(View);

    public async Task<BugResponse> CreateAsync(Actor actor, CreateBugRequest input)
    {
        if (await projects.GetByIdAsync(input.ProjectId) == null)
            throw new RequestError(404, "Project not found.");
        var bug = new Bug
        {
            Title = input.Title.Trim(), Description = input.Description, Priority = input.Priority,
            ProjectId = input.ProjectId, CreatedById = actor.Id
        };
        await bugs.SaveAsync(bug, actor, "Reported");
        return View(bug);
    }

    public async Task<BugResponse> EditAsync(Actor actor, int id, EditBugRequest input)
    {
        var bug = await bugs.GetAsync(actor, id);
        if (!actor.Admin && actor.Id != bug.CreatedById) throw new RequestError(403, "Reporter only.");
        bug.Title = input.Title.Trim();
        bug.Description = input.Description;
        bug.Priority = input.Priority;
        await bugs.SaveAsync(bug, actor, "Edited details");
        return View(bug);
    }

    public async Task<BugResponse> AssignAsync(Actor actor, int id, int userId)
    {
        var bug = await bugs.GetAsync(actor, id);
        var user = await users.GetUserByIdAsync(userId) ?? throw new RequestError(404, "User not found.");
        if (!user.Roles.Any(r => r.Name == "Developer"))
            throw new RequestError(400, "Assign a developer.");
        if (bug.AssignedToId == userId || bug.Status is BugStatus.Closed or BugStatus.Resolved)
            throw new RequestError(409, "Choose a different developer for an active bug.");
        bug.AssignedToId = userId;
        await bugs.SaveAsync(bug, actor, $"Assigned to user {userId}", userId);
        return View(bug);
    }

    public async Task<BugResponse> UpdateStatusAsync(Actor actor, int id, UpdateBugStatusRequest input)
    {
        var bug = await bugs.GetAsync(actor, id);
        var next = input.Status!.Value;
        bool allowed = next is BugStatus.InProgress or BugStatus.Resolved
            ? actor.Role == "Developer" && actor.Id == bug.AssignedToId
            : actor.Admin || actor.Id == bug.CreatedById;
        if (!allowed) throw new RequestError(403, "Status change not permitted.");
        if (!bug.CanTransition(next)) throw new RequestError(409, "Invalid status transition.");
        bug.Status = next;
        await bugs.SaveAsync(bug, actor, $"Status changed to {next}");
        return View(bug);
    }

    public async Task DeleteAsync(Actor actor, int id)
    {
        var bug = await bugs.GetAsync(actor, id);
        await bugs.SaveAsync(bug, actor, "Deleted", delete: true);
    }
}
