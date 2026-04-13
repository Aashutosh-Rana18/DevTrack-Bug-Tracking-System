using DevTrack.Application.DTOs;
using DevTrack.Application.Interfaces;
using DevTrack.Domain.Entities;
using DevTrack.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DevTrack.Infrastructure.Repositories;

public class ProjectRepository(DevTrackDbContext db) : IProjectRepository
{
    public Task<Project?> GetByIdAsync(int id) => db.Projects.SingleOrDefaultAsync(p => p.Id == id);

    public Task<List<ProjectView>> ListAsync() => db.Projects.OrderBy(p => p.Id)
        .Select(p => new ProjectView(p.Id, p.Name, p.Description)).ToListAsync();

    public async Task SaveAsync(Project project, bool delete = false)
    {
        if (delete) db.Projects.Remove(project);
        else if (project.Id == 0) db.Projects.Add(project);
        await db.SaveChangesAsync();
    }
}
