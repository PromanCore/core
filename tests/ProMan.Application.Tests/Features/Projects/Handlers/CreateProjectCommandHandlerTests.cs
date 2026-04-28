using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Commands.CreateProject;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Projects.Handlers;

public class CreateProjectCommandHandlerTests
{
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IProjectRepository _projectRepository = Substitute.For<IProjectRepository>();
    private readonly IActivityLogService _activityLogService = Substitute.For<IActivityLogService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CreateProjectCommandHandler _handler;

    public CreateProjectCommandHandlerTests()
    {
        _handler = new CreateProjectCommandHandler(
            _currentUserService,
            _projectRepository,
            _activityLogService,
            _unitOfWork);
    }

    [Fact]
    public async Task Handle_Given_ValidRequest_Should_CreateActiveProjectAndLogActivity()
    {
        var userId = Guid.NewGuid();
        Project? createdProject = null;

        _currentUserService.UserId.Returns(userId);
        _projectRepository.AddAsync(Arg.Do<Project>(project => createdProject = project), Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult(callInfo.Arg<Project>()));

        var command = new CreateProjectCommand
        {
            ProjectName = "AI Delivery Assistant",
            Description = "Launch support workflow",
            ProjectType = "AI/ML",
            IndustryDomain = "Logistics",
            StartDate = "2025-03-01",
            ExpectedEndDate = "2025-09-30"
        };

        var result = await _handler.Handle(command, CancellationToken.None);

        createdProject.Should().NotBeNull();
        createdProject!.OwnerId.Should().Be(userId);
        createdProject.Status.Should().Be(ProjectStatus.Active);
        createdProject.TeamMemberCount.Should().Be(0);
        createdProject.ProjectType.Should().Be(ProjectType.AiMl);
        result.ProjectName.Should().Be("AI Delivery Assistant");
        result.ProjectType.Should().Be("AI/ML");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _activityLogService.Received(1).LogActivityAsync(
            Arg.Any<Guid>(),
            ActivityType.ProjectCreated,
            Arg.Is<string>(description => description.Contains("AI Delivery Assistant")),
            userId,
            Arg.Any<object?>());
    }
}
