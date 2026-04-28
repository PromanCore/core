using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Queries.GetProjectDetails;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Projects.Handlers;

public class GetProjectDetailsQueryHandlerTests
{
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IProjectAuthorizationService _projectAuthorizationService = Substitute.For<IProjectAuthorizationService>();
    private readonly IAnalysisResultRepository _analysisResultRepository = Substitute.For<IAnalysisResultRepository>();
    private readonly IReportRepository _reportRepository = Substitute.For<IReportRepository>();
    private readonly GetProjectDetailsQueryHandler _handler;

    public GetProjectDetailsQueryHandlerTests()
    {
        _handler = new GetProjectDetailsQueryHandler(
            _currentUserService,
            _projectAuthorizationService,
            _analysisResultRepository,
            _reportRepository);
    }

    [Fact]
    public async Task Handle_Given_ProjectWithAnalyses_Should_ReturnAggregatedStatuses()
    {
        var userId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = userId,
            ProjectName = "Optimization Project",
            TeamMemberCount = 7,
            Status = ProjectStatus.Active
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAsync(project.Id, userId, Arg.Any<CancellationToken>())
            .Returns(project);
        _analysisResultRepository.GetLatestAsync(project.Id, AnalysisType.Team, null, Arg.Any<CancellationToken>())
            .Returns(new AnalysisResult
            {
                ProjectId = project.Id,
                AnalysisType = AnalysisType.Team,
                Status = AnalysisStatus.Completed,
                UpdatedAt = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc)
            });
        _analysisResultRepository.GetLatestAsync(project.Id, AnalysisType.Risk, null, Arg.Any<CancellationToken>())
            .Returns(new AnalysisResult
            {
                ProjectId = project.Id,
                AnalysisType = AnalysisType.Risk,
                Status = AnalysisStatus.Failed,
                UpdatedAt = new DateTime(2026, 1, 12, 8, 0, 0, DateTimeKind.Utc)
            });
        _analysisResultRepository.GetLatestAsync(project.Id, AnalysisType.Success, null, Arg.Any<CancellationToken>())
            .Returns((AnalysisResult?)null);
        _reportRepository.CountByProjectAsync(project.Id, Arg.Any<CancellationToken>())
            .Returns(3);

        var result = await _handler.Handle(new GetProjectDetailsQuery { ProjectId = project.Id }, CancellationToken.None);

        result.Project.ProjectName.Should().Be("Optimization Project");
        result.TeamSummary.MemberCount.Should().Be(7);
        result.ModuleStatuses.TeamOptimization.Status.Should().Be("completed");
        result.ModuleStatuses.RiskAnalysis.Status.Should().Be("failed");
        result.ModuleStatuses.SuccessPrediction.Status.Should().Be("not_started");
        result.ModuleStatuses.SuccessPrediction.LatestAnalysisTimestamp.Should().BeNull();
        result.ReportCount.Should().Be(3);
    }
}
