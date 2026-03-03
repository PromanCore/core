using FluentValidation.Results;
using ProMan.Application.Features.Auth;
using ProMan.Application.Features.Notes;
using ProMan.Application.Features.Notes.Commands.AddFollowUpNote;
using ProMan.Application.Features.Projects;
using ProMan.Application.Features.Projects.Commands.CreateProject;
using ProMan.Application.Features.Projects.Commands.UpdateProject;
using ProMan.Application.Features.Projects.Queries.GetProjects;
using ProMan.Application.Features.Reports;
using ProMan.Application.Features.Reports.Commands.GenerateReport;
using ProMan.Application.Features.RiskData;
using ProMan.Application.Features.RiskData.Commands.EnterRiskData;
using ProMan.Application.Features.RiskData.Commands.UpdateRiskData;
using ProMan.Application.Features.SuccessData;
using ProMan.Application.Features.SuccessData.Commands.EnterSuccessData;
using ProMan.Application.Features.SuccessData.Commands.UpdateSuccessData;
using ProMan.Application.Features.TeamMembers;
using ProMan.Application.Features.TeamMembers.Commands.AddTeamMember;
using ProMan.Application.Features.TeamMembers.Commands.UpdateTeamMember;

namespace ProMan.Application.Common.Exceptions;

public static class RequestValidationExceptionFactory
{
    public static ValidationException Create<TRequest>(TRequest request, IReadOnlyList<ValidationFailure> failures)
        where TRequest : notnull
    {
        return request switch
        {
            CreateProjectCommand => ProjectsValidationExceptionFactory.Create(request, failures),
            UpdateProjectCommand => ProjectsValidationExceptionFactory.Create(request, failures),
            GetProjectsQuery => ProjectsValidationExceptionFactory.Create(request, failures),
            AddFollowUpNoteCommand => NotesValidationExceptionFactory.Create(request, failures),
            AddTeamMemberCommand => TeamMembersValidationExceptionFactory.Create(request, failures),
            UpdateTeamMemberCommand => TeamMembersValidationExceptionFactory.Create(request, failures),
            EnterRiskDataCommand => RiskDataValidationExceptionFactory.Create(request, failures),
            UpdateRiskDataCommand => RiskDataValidationExceptionFactory.Create(request, failures),
            EnterSuccessDataCommand => SuccessDataValidationExceptionFactory.Create(request, failures),
            UpdateSuccessDataCommand => SuccessDataValidationExceptionFactory.Create(request, failures),
            GenerateReportCommand => ReportsValidationExceptionFactory.Create(request, failures),
            _ => AuthValidationExceptionFactory.Create(request, failures)
        };
    }
}
