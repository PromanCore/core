using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.DTOs;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Projects.Commands.ArchiveProject;

public class ArchiveProjectCommandHandler : IRequestHandler<ArchiveProjectCommand, ProjectActionMessageDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IProjectRepository _projectRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public ArchiveProjectCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IProjectRepository projectRepository,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _projectRepository = projectRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<ProjectActionMessageDto> Handle(ArchiveProjectCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        if (project.Status == ProjectStatus.Archived || project.ArchivedAt.HasValue)
            throw new BadRequestException("Project is already archived");

        project.Status = ProjectStatus.Archived;
        project.ArchivedAt = DateTime.UtcNow;

        _projectRepository.Update(project);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityLogService.LogActivityAsync(
            project.Id,
            ActivityType.ProjectArchived,
            $"Project '{project.ProjectName}' was archived.",
            userId,
            new
            {
                projectName = project.ProjectName,
                archivedAt = project.ArchivedAt
            });

        return new ProjectActionMessageDto
        {
            Message = "Project archived successfully"
        };
    }
}
