using System.Collections.Generic;

namespace DevTrack.Domain.Entities;

public class User
{
    public Guid SessionId { get; set; } = Guid.NewGuid();
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    public ICollection<Role> Roles { get; set; } = new List<Role>();
    public ICollection<Bug> ReportedBugs { get; set; } = new List<Bug>();
    public ICollection<Bug> AssignedBugs { get; set; } = new List<Bug>();
}
