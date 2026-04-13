using DevTrack.Application.Interfaces;
using DevTrack.Domain.Entities;
using DevTrack.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace DevTrack.Infrastructure.Repositories;

public class ProjectRepository : IProjectRepository
{
    private readonly DevTrackDbContext _context;

    public ProjectRepository(DevTrackDbContext context)
    {
        _context = context;
    }

    public async Task<Project?> GetByIdAsync(int id)
    {
        return await _context.Projects.FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task AddAsync(Project project)
    {
        await _context.Projects.AddAsync(project);
        await _context.SaveChangesAsync();
    }
}
