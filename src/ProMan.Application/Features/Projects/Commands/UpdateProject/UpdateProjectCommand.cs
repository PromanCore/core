using System.Text.Json.Serialization;
using MediatR;
using ProMan.Application.Features.Projects.DTOs;

namespace ProMan.Application.Features.Projects.Commands.UpdateProject;

public class UpdateProjectCommand : IRequest<ProjectDto>
{
    private string? _projectName;
    private string? _description;
    private string? _projectType;
    private string? _industryDomain;
    private string? _startDate;
    private string? _expectedEndDate;
    private string? _status;

    [JsonIgnore]
    public Guid ProjectId { get; set; }

    [JsonIgnore]
    public bool UpdateProject => HasProjectName
                                 || HasDescription
                                 || HasProjectType
                                 || HasIndustryDomain
                                 || HasStartDate
                                 || HasExpectedEndDate
                                 || HasStatus;

    [JsonIgnore]
    public bool HasProjectName { get; private set; }

    [JsonIgnore]
    public bool HasDescription { get; private set; }

    [JsonIgnore]
    public bool HasProjectType { get; private set; }

    [JsonIgnore]
    public bool HasIndustryDomain { get; private set; }

    [JsonIgnore]
    public bool HasStartDate { get; private set; }

    [JsonIgnore]
    public bool HasExpectedEndDate { get; private set; }

    [JsonIgnore]
    public bool HasStatus { get; private set; }

    public string? ProjectName
    {
        get => _projectName;
        set
        {
            _projectName = value;
            HasProjectName = true;
        }
    }

    public string? Description
    {
        get => _description;
        set
        {
            _description = value;
            HasDescription = true;
        }
    }

    public string? ProjectType
    {
        get => _projectType;
        set
        {
            _projectType = value;
            HasProjectType = true;
        }
    }

    public string? IndustryDomain
    {
        get => _industryDomain;
        set
        {
            _industryDomain = value;
            HasIndustryDomain = true;
        }
    }

    public string? StartDate
    {
        get => _startDate;
        set
        {
            _startDate = value;
            HasStartDate = true;
        }
    }

    public string? ExpectedEndDate
    {
        get => _expectedEndDate;
        set
        {
            _expectedEndDate = value;
            HasExpectedEndDate = true;
        }
    }

    public string? Status
    {
        get => _status;
        set
        {
            _status = value;
            HasStatus = true;
        }
    }
}
