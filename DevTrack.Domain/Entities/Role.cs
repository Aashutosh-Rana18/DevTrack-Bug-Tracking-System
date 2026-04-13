using System.Collections.Generic;

namespace DevTrack.Domain.Entities;

public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty; // Admin, Developer, Tester

    public ICollection<User> Users { get; set; } = new List<User>();
}
