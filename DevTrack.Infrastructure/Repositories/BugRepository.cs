using DevTrack.Application.Interfaces;
using DevTrack.Domain.Entities;
using DevTrack.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DevTrack.Infrastructure.Repositories;

public class BugRepository : IBugRepository
{
    private readonly DevTrackDbContext _context;

    public BugRepository(DevTrackDbContext context)
    {
        _context = context;
    }

    public async Task<Bug?> GetByIdAsync(int id)
    {
        return await _context.Bugs
            .Include(b => b.CreatedBy)
            .Include(b => b.AssignedTo)
            .Include(b => b.Project)
            .FirstOrDefaultAsync(b => b.Id == id);
    }

    public async Task<IEnumerable<Bug>> GetAllAsync()
    {
        return await _context.Bugs
            .Include(b => b.Project)
            .Include(b => b.AssignedTo)
            .ToListAsync();
    }

    public async Task AddAsync(Bug bug)
    {
        await _context.Bugs.AddAsync(bug);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Bug bug)
    {
        _context.Bugs.Update(bug);
        await _context.SaveChangesAsync();
    }
}
