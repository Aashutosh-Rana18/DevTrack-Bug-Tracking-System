using System.ComponentModel.DataAnnotations;
using DevTrack.Domain.Enums;

namespace DevTrack.Application.DTOs;

public class EditBugRequest
{
    [Required, MaxLength(180)] public string Title { get; set; } = "";
    [MaxLength(4000)] public string Description { get; set; } = "";
    [EnumDataType(typeof(BugPriority))] public BugPriority Priority { get; set; } = BugPriority.Medium;
}

public sealed class CreateBugRequest : EditBugRequest
{
    [Range(1, int.MaxValue)] public int ProjectId { get; set; }
}

public class UpdateBugStatusRequest
{
    [Required, EnumDataType(typeof(BugStatus))] public BugStatus? Status { get; set; }
}

public record BugResponse(int Id, string Title, string Description, string Status, string Priority,
    int ProjectId, int CreatedById, int? AssignedToId, DateTime CreatedAt, DateTime? UpdatedAt);

public record Actor(int Id, string Role)
{
    public bool Admin => Role == "Admin";
}

public record Activity(int Id, int EntityId, int UserId, string Action, DateTime Timestamp);
public record Notification(int BugId, string Title, DateTime Timestamp);

public class CommentRequest
{
    [Required, MaxLength(2000)] public string Text { get; set; } = "";
}

public record CommentView(int Id, int UserId, string Text, DateTime CreatedAt);
