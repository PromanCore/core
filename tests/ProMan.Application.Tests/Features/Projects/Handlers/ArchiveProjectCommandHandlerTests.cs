using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Commands.ArchiveProject;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Projects.Handlers;

public class ArchiveProjectCommandHandlerTests
{
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IProjectAuthorizationService _projectAuthorizationService = Substitute.For<IProjectAuthorizationService>();
    private readonly IProjectRepository _projectRepository = Substitute.For<IProjectRepository>();
    private readonly IActivityLogService _activityLogService = Substitute.For<IActivityLogService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ArchiveProjectCommandHandler _handler;

    public ArchiveProjectCommandHandlerTests()
    {
        _handler = new ArchiveProjectCommandHandler(
            _currentUserService,
            _projectAuthorizationService,
            _projectRepository,
            _activityLogService,
            _unitOfWork);
    }

    [Fact]
    public async Task Handle_Given_ActiveProject_Should_ArchiveProject_AndLogActivity()
    {
        var userId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = userId,
            ProjectName = "Archive Me",
            Status = ProjectStatus.Active
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAsync(project.Id, userId, Arg.Any<CancellationToken>())
            .Returns(project);

        var result = await _handler.Handle(new ArchiveProjectCommand { ProjectId = project.Id }, CancellationToken.None);

        project.Status.Should().Be(ProjectStatus.Archived);
        project.ArchivedAt.Should().NotBeNull();
        result.Message.Should().Be("Project archived successfully");
        _projectRepository.Received(1).Update(project);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _activityLogService.Received(1).LogActivityAsync(
            project.Id,
            ActivityType.ProjectArchived,
            Arg.Is<string>(description => description.Contains("Archive Me")),
            userId,
            Arg.Any<object?>());
    }

    [Fact]
    public async Task Handle_Given_ArchivedProject_Should_ThrowBadRequestException()
    {
        var userId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = userId,
            ProjectName = "Archive Me",
            Status = ProjectStatus.Archived,
            ArchivedAt = DateTime.UtcNow
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAsync(project.Id, userId, Arg.Any<CancellationToken>())
            .Returns(project);

        var act = () => _handler.Handle(new ArchiveProjectCommand { ProjectId = project.Id }, CancellationToken.None);

        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("Project is already archived");
    }
}
