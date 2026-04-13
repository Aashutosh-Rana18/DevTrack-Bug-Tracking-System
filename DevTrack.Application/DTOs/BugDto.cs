using System;
using DevTrack.Domain.Enums;

namespace DevTrack.Application.DTOs;

public class CreateBugRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public BugPriority Priority { get; set; }
    public int ProjectId { get; set; }
}

public class UpdateBugStatusRequest
{
    public BugStatus Status { get; set; }
}

public class BugResponse
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public int ProjectId { get; set; }
    public int CreatedById { get; set; }
    public int? AssignedToId { get; set; }
    public DateTime CreatedAt { get; set; }
}
