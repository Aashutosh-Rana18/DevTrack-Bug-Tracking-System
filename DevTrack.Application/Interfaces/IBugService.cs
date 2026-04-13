using DevTrack.Application.DTOs;

namespace DevTrack.Application.Interfaces;

public interface IBugService
{
    Task<BugResponse> CreateAsync(Actor actor, CreateBugRequest input);
    Task<BugResponse> EditAsync(Actor actor, int id, EditBugRequest input);
    Task<BugResponse> AssignAsync(Actor actor, int id, int userId);
    Task<BugResponse> UpdateStatusAsync(Actor actor, int id, UpdateBugStatusRequest input);
    Task<IEnumerable<BugResponse>> ListAsync(Actor actor);
    Task<BugResponse> GetAsync(Actor actor, int id);
    Task DeleteAsync(Actor actor, int id);
}
