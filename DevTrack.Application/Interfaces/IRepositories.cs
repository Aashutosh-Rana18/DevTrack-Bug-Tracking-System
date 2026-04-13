using DevTrack.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DevTrack.Application.Interfaces;

public interface IBugRepository
{
    Task<Bug?> GetByIdAsync(int id);
    Task<IEnumerable<Bug>> GetAllAsync();
    Task AddAsync(Bug bug);
    Task UpdateAsync(Bug bug);
}

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(int id);
    Task AddAsync(Project project);
}
