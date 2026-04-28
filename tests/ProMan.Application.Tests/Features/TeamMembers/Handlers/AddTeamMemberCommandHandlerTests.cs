using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamMembers.Commands.AddTeamMember;
using ProMan.Application.Features.TeamMembers.DTOs;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.TeamMembers.Handlers;

public class AddTeamMemberCommandHandlerTests
{
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IProjectAuthorizationService _projectAuthorizationService = Substitute.For<IProjectAuthorizationService>();
    private readonly IProjectRepository _projectRepository = Substitute.For<IProjectRepository>();
    private readonly ITeamMemberRepository _teamMemberRepository = Substitute.For<ITeamMemberRepository>();
    private readonly IActivityLogService _activityLogService = Substitute.For<IActivityLogService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly AddTeamMemberCommandHandler _handler;

    public AddTeamMemberCommandHandlerTests()
    {
        _handler = new AddTeamMemberCommandHandler(
            _currentUserService,
            _projectAuthorizationService,
            _projectRepository,
            _teamMemberRepository,
            _activityLogService,
            _unitOfWork);
    }

    [Fact]
    public async Task Handle_Given_ValidRequest_Should_CreateMember_AndIncrementProjectCounter()
    {
        var userId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = userId,
            ProjectName = "Project Atlas",
            TeamMemberCount = 2,
            Status = ProjectStatus.Active
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(project.Id, userId, Arg.Any<CancellationToken>())
            .Returns(project);
        _teamMemberRepository.AddAsync(Arg.Any<TeamMember>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult(callInfo.Arg<TeamMember>()));

        var result = await _handler.Handle(new AddTeamMemberCommand
        {
            ProjectId = project.Id,
            Name = "Alex Chen",
            Role = "Backend Developer",
            ExperienceLevel = "Senior",
            Skills =
            [
                new TeamMemberSkillInput { SkillName = "Java", ProficiencyLevel = "Expert" },
                new TeamMemberSkillInput { SkillName = "Docker", ProficiencyLevel = "Intermediate" }
            ]
        }, CancellationToken.None);

        result.Name.Should().Be("Alex Chen");
        result.ExperienceLevel.Should().Be("Senior");
        result.Skills.Should().HaveCount(2);
        project.TeamMemberCount.Should().Be(3);
        _projectRepository.Received(1).Update(project);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _activityLogService.Received(1).LogActivityAsync(
            project.Id,
            ActivityType.TeamMemberAdded,
            Arg.Is<string>(description => description.Contains("Alex Chen")),
            userId,
            Arg.Any<object?>());
    }
}
