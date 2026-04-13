using System;
using System.Collections.Generic;

namespace DevTrack.Domain.Entities;

public class Project
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public ICollection<Bug> Bugs { get; set; } = new List<Bug>();
}
