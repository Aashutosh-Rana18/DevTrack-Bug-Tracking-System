using DevTrack.Application.DTOs;
using DevTrack.Application.Interfaces;
using DevTrack.Application.Services;
using DevTrack.Domain.Entities;
using DevTrack.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DevTrack.Infrastructure.Repositories;

public class BugRepository(DevTrackDbContext db) : IBugRepository
{
    private IQueryable<Bug> Visible(Actor actor) => db.Bugs.Where(b =>
        actor.Admin || b.CreatedById == actor.Id || b.AssignedToId == actor.Id);

    public async Task<Bug> GetAsync(Actor actor, int id) =>
        await Visible(actor).SingleOrDefaultAsync(b => b.Id == id)
            ?? throw new RequestError(404, "Bug not found.");

    public Task<List<Bug>> ListAsync(Actor actor) =>
        Visible(actor).AsNoTracking().OrderBy(b => b.Id).ToListAsync();

    public async Task SaveAsync(Bug bug, Actor actor, string action, int? recipient = null, bool delete = false)
    {
        // Identity keys are assigned by SQL. Keep the insert and audit entry in one transaction.
        await using var tx = await db.Database.BeginTransactionAsync();
        if (bug.Id == 0)
        {
            db.Bugs.Add(bug);
            await db.SaveChangesAsync();
        }
        else if (delete) db.Bugs.Remove(bug);
        else bug.UpdatedAt = DateTime.UtcNow;

        db.ActivityLogs.Add(new ActivityLog
        {
            UserId = actor.Id, EntityName = nameof(Bug), EntityId = bug.Id,
            Action = action, RecipientId = recipient
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public Task<List<Activity>> ActivityAsync(int id) => db.ActivityLogs
        .Where(a => a.EntityName == nameof(Bug) && a.EntityId == id).OrderBy(a => a.Id)
        .Select(a => new Activity(a.Id, a.EntityId, a.UserId, a.Action, a.Timestamp)).ToListAsync();

    public Task<List<Notification>> InboxAsync(int userId) =>
        (from a in db.ActivityLogs
         join b in db.Bugs on a.EntityId equals b.Id
         where a.EntityName == nameof(Bug) && a.RecipientId == userId && b.AssignedToId == userId
         orderby a.Id descending
         select new Notification(b.Id, b.Title, a.Timestamp)).ToListAsync();

    public Task<List<CommentView>> CommentsAsync(int id) =>
        db.Comments.Where(c => c.BugId == id).OrderBy(c => c.Id)
            .Select(c => new CommentView(c.Id, c.UserId, c.Text, c.CreatedAt)).ToListAsync();

    public async Task<Comment> GetCommentAsync(int id, int commentId, int userId) =>
        await db.Comments.SingleOrDefaultAsync(c => c.BugId == id && c.Id == commentId && c.UserId == userId)
            ?? throw new RequestError(404, "Comment not found.");

    public void AddComment(Comment comment) => db.Comments.Add(comment);
    public void RemoveComment(Comment comment) => db.Comments.Remove(comment);
}
