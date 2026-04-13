using DevTrack.Application.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DevTrack.Application.Interfaces;

public interface IBugService
{
    Task<BugResponse> CreateBugAsync(int userId, CreateBugRequest request);
    Task<BugResponse> AssignBugAsync(int bugId, int assignedToUserId);
    Task<BugResponse> UpdateStatusAsync(int bugId, UpdateBugStatusRequest request);
    Task<IEnumerable<BugResponse>> GetAllBugsAsync();
    Task<BugResponse> GetBugByIdAsync(int id);
}
