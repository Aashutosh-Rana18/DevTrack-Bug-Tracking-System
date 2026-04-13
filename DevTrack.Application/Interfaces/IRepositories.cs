using DevTrack.Domain.Entities;
using DevTrack.Application.DTOs;

namespace DevTrack.Application.Interfaces;

public interface IBugRepository
{
    Task<Bug> GetAsync(Actor actor, int id);
    Task<List<Bug>> ListAsync(Actor actor);
    Task SaveAsync(Bug bug, Actor actor, string action, int? recipient = null, bool delete = false);
    Task<List<Activity>> ActivityAsync(int id);
    Task<List<Notification>> InboxAsync(int userId);
    Task<List<CommentView>> CommentsAsync(int id);
    Task<Comment> GetCommentAsync(int id, int commentId, int userId);
    void AddComment(Comment comment);
    void RemoveComment(Comment comment);
}

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(int id);
    Task<List<ProjectView>> ListAsync();
    Task SaveAsync(Project project, bool delete = false);
}
