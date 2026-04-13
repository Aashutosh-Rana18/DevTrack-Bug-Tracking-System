using DevTrack.Application.DTOs;
using DevTrack.Application.Interfaces;
using DevTrack.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevTrack.API.Controllers;

[ApiController, Authorize, Route("api/projects")]
public class ProjectsController(IProjectRepository projects) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() => Ok(await projects.ListAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var p = await projects.GetByIdAsync(id);
        return p == null ? NotFound() : Ok(new ProjectView(p.Id, p.Name, p.Description));
    }

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(ProjectRequest input)
    {
        var project = new Project { Name = input.Name.Trim(), Description = input.Description };
        await projects.SaveAsync(project);
        return CreatedAtAction(nameof(Get), new { id = project.Id }, new { project.Id });
    }

    [HttpPut("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, ProjectRequest input)
    {
        var project = await projects.GetByIdAsync(id);
        if (project == null) return NotFound();
        project.Name = input.Name.Trim();
        project.Description = input.Description;
        await projects.SaveAsync(project);
        return NoContent();
    }

    [HttpDelete("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var project = await projects.GetByIdAsync(id);
        if (project == null) return NotFound();
        await projects.SaveAsync(project, delete: true);
        return NoContent();
    }
}
