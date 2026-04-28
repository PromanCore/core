using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Commands.RestoreProject;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Projects.Handlers;

public class RestoreProjectCommandHandlerTests
{
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IProjectAuthorizationService _projectAuthorizationService = Substitute.For<IProjectAuthorizationService>();
    private readonly IProjectRepository _projectRepository = Substitute.For<IProjectRepository>();
    private readonly IActivityLogService _activityLogService = Substitute.For<IActivityLogService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly RestoreProjectCommandHandler _handler;

    public RestoreProjectCommandHandlerTests()
    {
        _handler = new RestoreProjectCommandHandler(
            _currentUserService,
            _projectAuthorizationService,
            _projectRepository,
            _activityLogService,
            _unitOfWork);
    }

    [Fact]
    public async Task Handle_Given_ArchivedProject_Should_RestoreProject_AndLogActivity()
    {
        var userId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = userId,
            ProjectName = "Restore Me",
            Description = "Project description",
            ProjectType = ProjectType.Web,
            IndustryDomain = "Retail",
            StartDate = new DateOnly(2025, 2, 1),
            ExpectedEndDate = new DateOnly(2025, 9, 30),
            TeamMemberCount = 7,
            Status = ProjectStatus.Archived,
            ArchivedAt = DateTime.UtcNow
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAsync(project.Id, userId, Arg.Any<CancellationToken>())
            .Returns(project);

        var result = await _handler.Handle(new RestoreProjectCommand { ProjectId = project.Id }, CancellationToken.None);

        project.Status.Should().Be(ProjectStatus.Active);
        project.ArchivedAt.Should().BeNull();
        result.Status.Should().Be("Active");
        result.ArchivedAt.Should().BeNull();
        _projectRepository.Received(1).Update(project);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _activityLogService.Received(1).LogActivityAsync(
            project.Id,
            ActivityType.ProjectRestored,
            Arg.Is<string>(description => description.Contains("Restore Me")),
            userId,
            Arg.Any<object?>());
    }

    [Fact]
    public async Task Handle_Given_NonArchivedProject_Should_ThrowBadRequestException()
    {
        var userId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = userId,
            ProjectName = "Restore Me",
            Status = ProjectStatus.Active
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAsync(project.Id, userId, Arg.Any<CancellationToken>())
            .Returns(project);

        var act = () => _handler.Handle(new RestoreProjectCommand { ProjectId = project.Id }, CancellationToken.None);

        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("Only archived projects can be restored");
    }
}
