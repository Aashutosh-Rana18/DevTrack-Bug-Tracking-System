using System.ComponentModel.DataAnnotations;

namespace DevTrack.Application.DTOs;

public class ProjectRequest
{
    [Required, MaxLength(150)] public string Name { get; set; } = "";
    [MaxLength(4000)] public string Description { get; set; } = "";
}

public record ProjectView(int Id, string Name, string Description);
