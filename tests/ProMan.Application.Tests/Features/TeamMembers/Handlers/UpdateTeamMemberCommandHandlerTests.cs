using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamMembers.Commands.UpdateTeamMember;
using ProMan.Application.Features.TeamMembers.DTOs;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.TeamMembers.Handlers;

public class UpdateTeamMemberCommandHandlerTests
{
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IProjectAuthorizationService _projectAuthorizationService = Substitute.For<IProjectAuthorizationService>();
    private readonly ITeamMemberAuthorizationService _teamMemberAuthorizationService = Substitute.For<ITeamMemberAuthorizationService>();
    private readonly ITeamMemberRepository _teamMemberRepository = Substitute.For<ITeamMemberRepository>();
    private readonly ISkillRepository _skillRepository = Substitute.For<ISkillRepository>();
    private readonly IActivityLogService _activityLogService = Substitute.For<IActivityLogService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly UpdateTeamMemberCommandHandler _handler;

    public UpdateTeamMemberCommandHandlerTests()
    {
        _handler = new UpdateTeamMemberCommandHandler(
            _currentUserService,
            _projectAuthorizationService,
            _teamMemberAuthorizationService,
            _teamMemberRepository,
            _skillRepository,
            _activityLogService,
            _unitOfWork);
    }

    [Fact]
    public async Task Handle_Given_SkillsProvided_Should_ReplaceExistingSkills()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var member = new TeamMember
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Name = "Alex Chen",
            ExperienceLevel = ExperienceLevel.Senior,
            Skills =
            [
                new Skill { SkillName = "Java", ProficiencyLevel = ProficiencyLevel.Expert }
            ]
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(projectId, userId, Arg.Any<CancellationToken>())
            .Returns(new Project { Id = projectId, OwnerId = userId, Status = ProjectStatus.Active });
        _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(projectId, member.Id, Arg.Any<CancellationToken>())
            .Returns(member);

        var result = await _handler.Handle(new UpdateTeamMemberCommand
        {
            ProjectId = projectId,
            MemberId = member.Id,
            ExperienceLevel = "Lead",
            Skills =
            [
                new TeamMemberSkillInput { SkillName = "Spring Boot", ProficiencyLevel = "Expert" },
                new TeamMemberSkillInput { SkillName = "Kubernetes", ProficiencyLevel = "Intermediate" }
            ]
        }, CancellationToken.None);

        result.ExperienceLevel.Should().Be("Lead");
        result.Skills.Should().HaveCount(2);
        await _skillRepository.Received(1).ReplaceAllForMemberAsync(
            member.Id,
            Arg.Is<IEnumerable<Skill>>(skills => skills.Count() == 2),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().CommitTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().RollbackTransactionAsync(Arg.Any<CancellationToken>());
        await _activityLogService.Received(1).LogActivityAsync(
            projectId,
            ActivityType.TeamMemberUpdated,
            Arg.Is<string>(description => description.Contains("Alex Chen")),
            userId,
            Arg.Any<object?>());
    }

    [Fact]
    public async Task Handle_Given_NoSkillsProvided_Should_PreserveExistingSkills()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var member = new TeamMember
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Name = "Alex Chen",
            Skills =
            [
                new Skill { SkillName = "Java", ProficiencyLevel = ProficiencyLevel.Expert }
            ]
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(projectId, userId, Arg.Any<CancellationToken>())
            .Returns(new Project { Id = projectId, OwnerId = userId, Status = ProjectStatus.Active });
        _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(projectId, member.Id, Arg.Any<CancellationToken>())
            .Returns(member);

        var result = await _handler.Handle(new UpdateTeamMemberCommand
        {
            ProjectId = projectId,
            MemberId = member.Id,
            Role = "Principal Engineer"
        }, CancellationToken.None);

        result.Role.Should().Be("Principal Engineer");
        result.Skills.Should().HaveCount(1);
        await _skillRepository.DidNotReceive()
            .ReplaceAllForMemberAsync(Arg.Any<Guid>(), Arg.Any<IEnumerable<Skill>>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().CommitTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().RollbackTransactionAsync(Arg.Any<CancellationToken>());
        await _activityLogService.Received(1).LogActivityAsync(
            projectId,
            ActivityType.TeamMemberUpdated,
            Arg.Is<string>(description => description.Contains("Alex Chen")),
            userId,
            Arg.Any<object?>());
    }

    [Fact]
    public async Task Handle_Given_SkillReplacementFailure_Should_RethrowWithoutManualRollback()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var member = new TeamMember
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Name = "Alex Chen",
            Skills =
            [
                new Skill { SkillName = "Java", ProficiencyLevel = ProficiencyLevel.Expert }
            ]
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(projectId, userId, Arg.Any<CancellationToken>())
            .Returns(new Project { Id = projectId, OwnerId = userId, Status = ProjectStatus.Active });
        _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(projectId, member.Id, Arg.Any<CancellationToken>())
            .Returns(member);
        _skillRepository.ReplaceAllForMemberAsync(member.Id, Arg.Any<IEnumerable<Skill>>(), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new InvalidOperationException("boom"));

        var act = () => _handler.Handle(new UpdateTeamMemberCommand
        {
            ProjectId = projectId,
            MemberId = member.Id,
            Skills =
            [
                new TeamMemberSkillInput { SkillName = "Spring Boot", ProficiencyLevel = "Expert" }
            ]
        }, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("boom");
        await _unitOfWork.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().CommitTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().RollbackTransactionAsync(Arg.Any<CancellationToken>());
    }
}
