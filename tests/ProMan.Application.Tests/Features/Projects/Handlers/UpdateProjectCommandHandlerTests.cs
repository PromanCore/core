using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Commands.UpdateProject;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Projects.Handlers;

public class UpdateProjectCommandHandlerTests
{
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IProjectAuthorizationService _projectAuthorizationService = Substitute.For<IProjectAuthorizationService>();
    private readonly IProjectRepository _projectRepository = Substitute.For<IProjectRepository>();
    private readonly IActivityLogService _activityLogService = Substitute.For<IActivityLogService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly UpdateProjectCommandHandler _handler;

    public UpdateProjectCommandHandlerTests()
    {
        _handler = new UpdateProjectCommandHandler(
            _currentUserService,
            _projectAuthorizationService,
            _projectRepository,
            _activityLogService,
            _unitOfWork);
    }

    [Fact]
    public async Task Handle_Given_PartialUpdate_Should_OnlyChangeProvidedFields()
    {
        var userId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = userId,
            ProjectName = "Original Project",
            Description = "Original description",
            ProjectType = ProjectType.Web,
            IndustryDomain = "Retail",
            StartDate = new DateOnly(2025, 2, 1),
            ExpectedEndDate = new DateOnly(2025, 8, 31),
            Status = ProjectStatus.Active,
            TeamMemberCount = 4
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(project.Id, userId, Arg.Any<CancellationToken>())
            .Returns(project);

        var command = new UpdateProjectCommand
        {
            ProjectId = project.Id,
            Description = "Updated description",
            ExpectedEndDate = "2025-09-30"
        };

        var result = await _handler.Handle(command, CancellationToken.None);

        result.ProjectName.Should().Be("Original Project");
        result.Description.Should().Be("Updated description");
        result.ProjectType.Should().Be("Web");
        result.ExpectedEndDate.Should().Be(new DateOnly(2025, 9, 30));
        result.TeamMemberCount.Should().Be(4);
        _projectRepository.Received(1).Update(project);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _activityLogService.Received(1).LogActivityAsync(
            project.Id,
            ActivityType.ProjectUpdated,
            Arg.Is<string>(description => description.Contains("Original Project")),
            userId,
            Arg.Any<object?>());
    }

    [Fact]
    public async Task Handle_Given_ArchivedProject_Should_ThrowApiException()
    {
        var userId = Guid.NewGuid();
        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(Arg.Any<Guid>(), userId, Arg.Any<CancellationToken>())
            .Returns<Task<Project>>(_ => throw new BadRequestException("Archived projects cannot be modified"));

        var command = new UpdateProjectCommand
        {
            ProjectId = Guid.NewGuid(),
            Description = "Updated description"
        };

        var act = () => _handler.Handle(command, CancellationToken.None);

        var exception = await act.Should().ThrowAsync<BadRequestException>();
        exception.Which.Message.Should().Be("Archived projects cannot be modified");
    }

    [Fact]
    public async Task Handle_Given_ArchiveStatusRequested_Should_ThrowApiException()
    {
        var userId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = userId,
            ProjectName = "Active Project",
            Status = ProjectStatus.Active
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(project.Id, userId, Arg.Any<CancellationToken>())
            .Returns(project);

        var command = new UpdateProjectCommand
        {
            ProjectId = project.Id,
            Status = "Archived"
        };

        var act = () => _handler.Handle(command, CancellationToken.None);

        var exception = await act.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(400);
        exception.Which.Message.Should().Be("Invalid status transition. Use the archive endpoint to archive a project");
    }
}
