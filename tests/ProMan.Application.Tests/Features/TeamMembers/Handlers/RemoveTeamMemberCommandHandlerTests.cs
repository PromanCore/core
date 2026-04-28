using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamMembers.Commands.RemoveTeamMember;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.TeamMembers.Handlers;

public class RemoveTeamMemberCommandHandlerTests
{
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IProjectAuthorizationService _projectAuthorizationService = Substitute.For<IProjectAuthorizationService>();
    private readonly ITeamMemberAuthorizationService _teamMemberAuthorizationService = Substitute.For<ITeamMemberAuthorizationService>();
    private readonly IProjectRepository _projectRepository = Substitute.For<IProjectRepository>();
    private readonly ITeamMemberRepository _teamMemberRepository = Substitute.For<ITeamMemberRepository>();
    private readonly IReportRepository _reportRepository = Substitute.For<IReportRepository>();
    private readonly IActivityLogService _activityLogService = Substitute.For<IActivityLogService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly RemoveTeamMemberCommandHandler _handler;

    public RemoveTeamMemberCommandHandlerTests()
    {
        _handler = new RemoveTeamMemberCommandHandler(
            _currentUserService,
            _projectAuthorizationService,
            _teamMemberAuthorizationService,
            _projectRepository,
            _teamMemberRepository,
            _reportRepository,
            _activityLogService,
            _unitOfWork);
    }

    [Fact]
    public async Task Handle_Given_ActiveProject_Should_DeleteMember_AndPersistChanges()
    {
        var userId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = userId,
            ProjectName = "Project Atlas",
            TeamMemberCount = 3,
            Status = ProjectStatus.Active
        };
        var member = new TeamMember
        {
            Id = Guid.NewGuid(),
            ProjectId = project.Id,
            Name = "Alex Chen"
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAsync(project.Id, userId, Arg.Any<CancellationToken>())
            .Returns(project);
        _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(project.Id, member.Id, Arg.Any<CancellationToken>())
            .Returns(member);

        var result = await _handler.Handle(new RemoveTeamMemberCommand
        {
            ProjectId = project.Id,
            MemberId = member.Id
        }, CancellationToken.None);

        result.Message.Should().Be("Team member removed successfully");
        project.TeamMemberCount.Should().Be(2);
        await _reportRepository.Received(1).ClearMemberReferenceAsync(member.Id, Arg.Any<CancellationToken>());
        _teamMemberRepository.Received(1).Delete(member);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().CommitTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().RollbackTransactionAsync(Arg.Any<CancellationToken>());
        await _activityLogService.Received(1).LogActivityAsync(
            project.Id,
            ActivityType.TeamMemberRemoved,
            Arg.Is<string>(description => description.Contains("Alex Chen")),
            userId,
            Arg.Any<object?>());
    }

    [Fact]
    public async Task Handle_Given_ArchivedProject_Should_ThrowBadRequest()
    {
        var userId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = userId,
            Status = ProjectStatus.Archived,
            ArchivedAt = DateTime.UtcNow
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAsync(project.Id, userId, Arg.Any<CancellationToken>())
            .Returns(project);

        var act = () => _handler.Handle(new RemoveTeamMemberCommand
        {
            ProjectId = project.Id,
            MemberId = Guid.NewGuid()
        }, CancellationToken.None);

        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("Cannot remove members from an archived project");
    }

    [Fact]
    public async Task Handle_Given_ClearMemberReferenceFailure_Should_RethrowWithoutManualRollback()
    {
        var userId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = userId,
            ProjectName = "Project Atlas",
            TeamMemberCount = 1,
            Status = ProjectStatus.Active
        };
        var member = new TeamMember
        {
            Id = Guid.NewGuid(),
            ProjectId = project.Id,
            Name = "Alex Chen"
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAsync(project.Id, userId, Arg.Any<CancellationToken>())
            .Returns(project);
        _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(project.Id, member.Id, Arg.Any<CancellationToken>())
            .Returns(member);
        _reportRepository.ClearMemberReferenceAsync(member.Id, Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new InvalidOperationException("boom"));

        var act = () => _handler.Handle(new RemoveTeamMemberCommand
        {
            ProjectId = project.Id,
            MemberId = member.Id
        }, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("boom");
        await _unitOfWork.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().CommitTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().RollbackTransactionAsync(Arg.Any<CancellationToken>());
    }
}
