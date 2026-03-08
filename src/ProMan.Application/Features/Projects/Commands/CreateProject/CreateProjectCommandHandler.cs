using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.Projects.DTOs;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;
using ValidationException = ProMan.Application.Common.Exceptions.ValidationException;

namespace ProMan.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommandHandler : IRequestHandler<CreateProjectCommand, ProjectDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectRepository _projectRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProjectCommandHandler(
        ICurrentUserService currentUserService,
        IProjectRepository projectRepository,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectRepository = projectRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<ProjectDto> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        if (!ProjectContractMapper.TryParseProjectType(request.ProjectType, out var projectType))
        {
            throw new ValidationException(
                ProjectContractMapper.InvalidProjectTypeMessage,
                new[]
                {
                    new ApiErrorDetail
                    {
                        Field = "projectType",
                        Message = ProjectContractMapper.InvalidProjectTypeMessage
                    }
                });
        }

        if (!ProjectContractMapper.TryParseDate(request.StartDate, out var startDate)
            || !ProjectContractMapper.TryParseDate(request.ExpectedEndDate, out var expectedEndDate))
        {
            throw new ValidationException(ProjectContractMapper.InvalidDateMessage);
        }

        var project = new Project
        {
            OwnerId = userId,
            ProjectName = request.ProjectName!.Trim(),
            Description = ProjectContractMapper.NormalizeOptionalString(request.Description),
            ProjectType = projectType,
            IndustryDomain = ProjectContractMapper.NormalizeOptionalString(request.IndustryDomain),
            StartDate = startDate,
            ExpectedEndDate = expectedEndDate,
            Status = ProjectStatus.Active,
            TeamMemberCount = 0
        };

        await _projectRepository.AddAsync(project, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityLogService.LogActivityAsync(
            project.Id,
            ActivityType.ProjectCreated,
            $"Project '{project.ProjectName}' was created.",
            userId,
            new
            {
                projectName = project.ProjectName,
                projectType = ProjectContractMapper.ToContractValue(project.ProjectType),
                industryDomain = project.IndustryDomain
            });

        return project.ToDto();
    }
}
