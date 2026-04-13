using DevTrack.Application.DTOs;
using DevTrack.Application.Interfaces;
using DevTrack.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DevTrack.Application.Services;

public class BugService : IBugService
{
    private readonly IBugRepository _bugRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IUserRepository _userRepository;

    public BugService(IBugRepository bugRepository, IProjectRepository projectRepository, IUserRepository userRepository)
    {
        _bugRepository = bugRepository;
        _projectRepository = projectRepository;
        _userRepository = userRepository;
    }

    public async Task<BugResponse> CreateBugAsync(int userId, CreateBugRequest request)
    {
        var project = await _projectRepository.GetByIdAsync(request.ProjectId);
        if (project == null) throw new Exception("Project not found.");

        var bug = new Bug
        {
            Title = request.Title,
            Description = request.Description,
            Priority = request.Priority,
            ProjectId = request.ProjectId,
            CreatedById = userId
        };

        await _bugRepository.AddAsync(bug);
        return MapToDto(bug);
    }

    public async Task<BugResponse> AssignBugAsync(int bugId, int assignedToUserId)
    {
        var bug = await _bugRepository.GetByIdAsync(bugId);
        if (bug == null) throw new Exception("Bug not found.");

        var user = await _userRepository.GetUserByIdAsync(assignedToUserId);
        if (user == null) throw new Exception("User not found.");

        bug.AssignedToId = assignedToUserId;
        bug.UpdatedAt = DateTime.UtcNow;

        await _bugRepository.UpdateAsync(bug);
        // Here you could trigger email notification mock
        Console.WriteLine($"[Mock Email] Bug '{bug.Title}' assigned to {user.Email}");

        return MapToDto(bug);
    }

    public async Task<BugResponse> UpdateStatusAsync(int bugId, UpdateBugStatusRequest request)
    {
        var bug = await _bugRepository.GetByIdAsync(bugId);
        if (bug == null) throw new Exception("Bug not found.");

        bug.Status = request.Status;
        bug.UpdatedAt = DateTime.UtcNow;

        await _bugRepository.UpdateAsync(bug);
        return MapToDto(bug);
    }

    public async Task<IEnumerable<BugResponse>> GetAllBugsAsync()
    {
        var bugs = await _bugRepository.GetAllAsync();
        return bugs.Select(MapToDto);
    }

    public async Task<BugResponse> GetBugByIdAsync(int id)
    {
        var bug = await _bugRepository.GetByIdAsync(id);
        if (bug == null) throw new Exception("Bug not found.");
        return MapToDto(bug);
    }

    private BugResponse MapToDto(Bug bug)
    {
        return new BugResponse
        {
            Id = bug.Id,
            Title = bug.Title,
            Description = bug.Description,
            Status = bug.Status.ToString(),
            Priority = bug.Priority.ToString(),
            ProjectId = bug.ProjectId,
            CreatedById = bug.CreatedById,
            AssignedToId = bug.AssignedToId,
            CreatedAt = bug.CreatedAt
        };
    }
}
