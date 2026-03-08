using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.Projects.DTOs;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;
using ValidationException = ProMan.Application.Common.Exceptions.ValidationException;

namespace ProMan.Application.Features.Projects.Commands.UpdateProject;

public class UpdateProjectCommandHandler : IRequestHandler<UpdateProjectCommand, ProjectDto>
{
    private const string InvalidStatusTransitionMessage =
        "Invalid status transition. Use the archive endpoint to archive a project";

    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IProjectRepository _projectRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProjectCommandHandler(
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

    public async Task<ProjectDto> Handle(UpdateProjectCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(
            request.ProjectId,
            userId,
            cancellationToken);
        var updatedFields = new List<string>();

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

        if (!ProjectContractMapper.TryParseDate(request.StartDate, out var requestedStartDate)
            || !ProjectContractMapper.TryParseDate(request.ExpectedEndDate, out var requestedExpectedEndDate))
        {
            throw new ValidationException(ProjectContractMapper.InvalidDateMessage);
        }

        var effectiveStartDate = request.HasStartDate ? requestedStartDate : project.StartDate;
        var effectiveExpectedEndDate = request.HasExpectedEndDate ? requestedExpectedEndDate : project.ExpectedEndDate;
        if (effectiveStartDate.HasValue
            && effectiveExpectedEndDate.HasValue
            && effectiveStartDate.Value >= effectiveExpectedEndDate.Value)
        {
            throw new ValidationException(
                "Start date must be before expected end date",
                new[]
                {
                    new ApiErrorDetail
                    {
                        Field = "startDate",
                        Message = "Start date must be before expected end date"
                    }
                });
        }

        if (request.HasStatus)
        {
            if (!ProjectContractMapper.TryParseProjectStatus(request.Status, out var requestedStatus))
            {
                throw new ValidationException(
                    ProjectContractMapper.InvalidUpdateStatusMessage,
                    new[]
                    {
                        new ApiErrorDetail
                        {
                            Field = "status",
                            Message = ProjectContractMapper.InvalidUpdateStatusMessage
                        }
                    });
            }

            if (requestedStatus == ProjectStatus.Archived
                || !IsAllowedStatusTransition(project.Status, requestedStatus))
            {
                throw new ApiException(
                    400,
                    InvalidStatusTransitionMessage,
                    new[]
                    {
                        new ApiErrorDetail
                        {
                            Field = "status",
                            Message = InvalidStatusTransitionMessage
                        }
                    });
            }

            project.Status = requestedStatus;
            updatedFields.Add("status");
        }

        if (request.HasProjectName)
        {
            project.ProjectName = request.ProjectName!.Trim();
            updatedFields.Add("projectName");
        }

        if (request.HasDescription)
        {
            project.Description = ProjectContractMapper.NormalizeOptionalString(request.Description);
            updatedFields.Add("description");
        }

        if (request.HasProjectType)
        {
            project.ProjectType = projectType;
            updatedFields.Add("projectType");
        }

        if (request.HasIndustryDomain)
        {
            project.IndustryDomain = ProjectContractMapper.NormalizeOptionalString(request.IndustryDomain);
            updatedFields.Add("industryDomain");
        }

        if (request.HasStartDate)
        {
            project.StartDate = requestedStartDate;
            updatedFields.Add("startDate");
        }

        if (request.HasExpectedEndDate)
        {
            project.ExpectedEndDate = requestedExpectedEndDate;
            updatedFields.Add("expectedEndDate");
        }

        _projectRepository.Update(project);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityLogService.LogActivityAsync(
            project.Id,
            ActivityType.ProjectUpdated,
            $"Project '{project.ProjectName}' was updated.",
            userId,
            new
            {
                projectName = project.ProjectName,
                updatedFields,
                projectType = ProjectContractMapper.ToContractValue(project.ProjectType),
                status = ProjectContractMapper.ToContractValue(project.Status)
            });

        return project.ToDto();
    }

    private static bool IsAllowedStatusTransition(ProjectStatus currentStatus, ProjectStatus requestedStatus)
    {
        return currentStatus switch
        {
            ProjectStatus.Active => requestedStatus is ProjectStatus.Active or ProjectStatus.Completed,
            ProjectStatus.Completed => requestedStatus is ProjectStatus.Completed or ProjectStatus.Active,
            _ => false
        };
    }
}
