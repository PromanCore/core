using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.Projects.Commands.ArchiveProject;
using ProMan.Application.Features.Projects.Commands.CreateProject;
using ProMan.Application.Features.Projects.Commands.RestoreProject;
using ProMan.Application.Features.Projects.Commands.UpdateProject;
using ProMan.Application.Features.Projects.DTOs;
using ProMan.Application.Features.Projects.Queries.GetProjectDetails;
using ProMan.Application.Features.Projects.Queries.GetProjects;

namespace ProMan.API.Controllers;

[Authorize]
[Route("api/projects")]
public class ProjectsController : BaseApiController
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ProjectDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<ProjectDto>>> CreateProject([FromBody] CreateProjectCommand command)
    {
        var result = await Mediator.Send(command);
        return CreatedResponse(result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ProjectSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProjectSummaryDto>>>> GetProjects([FromQuery] GetProjectsQuery query)
    {
        var result = await Mediator.Send(query);
        return OkPagedResponse(result.Items, result.TotalCount, result.Page, result.PageSize);
    }

    [HttpGet("{projectId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ProjectDetailsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProjectDetailsDto>>> GetProjectDetails([FromRoute] Guid projectId)
    {
        var result = await Mediator.Send(new GetProjectDetailsQuery { ProjectId = projectId });
        return OkResponse(result);
    }

    [HttpPut("{projectId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ProjectDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProjectDto>>> UpdateProject(
        [FromRoute] Guid projectId,
        [FromBody] UpdateProjectCommand command)
    {
        command.ProjectId = projectId;
        var result = await Mediator.Send(command);
        return OkResponse(result);
    }

    [HttpPost("{projectId:guid}/archive")]
    [ProducesResponseType(typeof(ApiResponse<ProjectActionMessageDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProjectActionMessageDto>>> ArchiveProject([FromRoute] Guid projectId)
    {
        var result = await Mediator.Send(new ArchiveProjectCommand { ProjectId = projectId });
        return OkResponse(result);
    }

    [HttpPost("{projectId:guid}/restore")]
    [ProducesResponseType(typeof(ApiResponse<RestoredProjectDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RestoredProjectDto>>> RestoreProject([FromRoute] Guid projectId)
    {
        var result = await Mediator.Send(new RestoreProjectCommand { ProjectId = projectId });
        return OkResponse(result);
    }
}
// Projects controller endpoints
