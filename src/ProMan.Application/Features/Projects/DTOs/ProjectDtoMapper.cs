using ProMan.Domain.Entities;

namespace ProMan.Application.Features.Projects.DTOs;

internal static class ProjectDtoMapper
{
    public static ProjectDto ToDto(this Project project)
    {
        return new ProjectDto
        {
            Id = project.Id,
            ProjectName = project.ProjectName,
            Description = project.Description,
            ProjectType = ProjectContractMapper.ToContractValue(project.ProjectType),
            IndustryDomain = project.IndustryDomain,
            StartDate = project.StartDate,
            ExpectedEndDate = project.ExpectedEndDate,
            Status = ProjectContractMapper.ToContractValue(project.Status),
            OwnerId = project.OwnerId,
            TeamMemberCount = project.TeamMemberCount,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt
        };
    }

    public static ProjectDetailsProjectDto ToDetailsProjectDto(this Project project)
    {
        return new ProjectDetailsProjectDto
        {
            Id = project.Id,
            ProjectName = project.ProjectName,
            Description = project.Description,
            ProjectType = ProjectContractMapper.ToContractValue(project.ProjectType),
            IndustryDomain = project.IndustryDomain,
            StartDate = project.StartDate,
            ExpectedEndDate = project.ExpectedEndDate,
            Status = ProjectContractMapper.ToContractValue(project.Status),
            OwnerId = project.OwnerId,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt
        };
    }

    public static RestoredProjectDto ToRestoredDto(this Project project)
    {
        return new RestoredProjectDto
        {
            Id = project.Id,
            ProjectName = project.ProjectName,
            Description = project.Description,
            ProjectType = ProjectContractMapper.ToContractValue(project.ProjectType),
            IndustryDomain = project.IndustryDomain,
            StartDate = project.StartDate,
            ExpectedEndDate = project.ExpectedEndDate,
            Status = ProjectContractMapper.ToContractValue(project.Status),
            OwnerId = project.OwnerId,
            TeamMemberCount = project.TeamMemberCount,
            ArchivedAt = project.ArchivedAt,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt
        };
    }
}
