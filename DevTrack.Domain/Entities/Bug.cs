using System;
using System.Collections.Generic;
using DevTrack.Domain.Enums;

namespace DevTrack.Domain.Entities;

public class Bug
{
    public bool CanTransition(BugStatus next) => AssignedToId.HasValue && (Status, next) is
        (BugStatus.Open, BugStatus.InProgress) or
        (BugStatus.InProgress, BugStatus.Resolved) or
        (BugStatus.Resolved, BugStatus.Closed or BugStatus.Open) or
        (BugStatus.Closed, BugStatus.Open);

    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    
    public BugStatus Status { get; set; } = BugStatus.Open;
    public BugPriority Priority { get; set; } = BugPriority.Medium;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public int CreatedById { get; set; }
    public User? CreatedBy { get; set; }

    public int? AssignedToId { get; set; }
    public User? AssignedTo { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
