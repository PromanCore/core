using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.TeamMembers.Services;

public class TeamMemberAuthorizationServiceTests
{
    private readonly ITeamMemberRepository _teamMemberRepository = Substitute.For<ITeamMemberRepository>();
    private readonly IFollowUpNoteRepository _followUpNoteRepository = Substitute.For<IFollowUpNoteRepository>();
    private readonly TeamMemberAuthorizationService _service;

    public TeamMemberAuthorizationServiceTests()
    {
        _service = new TeamMemberAuthorizationService(_teamMemberRepository, _followUpNoteRepository);
    }

    [Fact]
    public async Task ValidateMemberBelongsToProjectAsync_Given_MissingMember_Should_ThrowNotFound()
    {
        var act = () => _service.ValidateMemberBelongsToProjectAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("Team member not found in this project");
    }

    [Fact]
    public async Task ValidateMemberBelongsToProjectAsync_Given_MemberInProject_Should_ReturnMember()
    {
        var member = new TeamMember
        {
            Id = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            Name = "Alex Chen"
        };

        _teamMemberRepository.GetByIdWithProjectCheckAsync(member.Id, member.ProjectId, Arg.Any<CancellationToken>())
            .Returns(member);

        var result = await _service.ValidateMemberBelongsToProjectAsync(member.ProjectId, member.Id, CancellationToken.None);

        result.Should().BeSameAs(member);
    }

    [Fact]
    public async Task ValidateMemberBelongsToProjectAsync_Given_MemberFromAnotherProject_Should_ThrowNotFound()
    {
        var memberId = Guid.NewGuid();
        var requestedProjectId = Guid.NewGuid();

        _teamMemberRepository.GetByIdWithProjectCheckAsync(memberId, requestedProjectId, Arg.Any<CancellationToken>())
            .Returns((TeamMember?)null);

        var act = () => _service.ValidateMemberBelongsToProjectAsync(requestedProjectId, memberId, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("Team member not found in this project");
    }

    [Fact]
    public async Task ValidateNoteBelongsToMemberAsync_Given_MissingNote_Should_ThrowNotFound()
    {
        var act = () => _service.ValidateNoteBelongsToMemberAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("Note not found");
    }

    [Fact]
    public async Task ValidateNoteBelongsToMemberAsync_Given_NoteForMember_Should_ReturnNote()
    {
        var note = new FollowUpNote
        {
            Id = Guid.NewGuid(),
            MemberId = Guid.NewGuid(),
            Content = "Strong leadership this sprint."
        };

        _followUpNoteRepository.GetByIdAsync(note.Id, Arg.Any<CancellationToken>())
            .Returns(note);

        var result = await _service.ValidateNoteBelongsToMemberAsync(note.MemberId, note.Id, CancellationToken.None);

        result.Should().BeSameAs(note);
    }

    [Fact]
    public async Task ValidateNoteBelongsToMemberAsync_Given_NoteForDifferentMember_Should_ThrowNotFound()
    {
        var note = new FollowUpNote
        {
            Id = Guid.NewGuid(),
            MemberId = Guid.NewGuid(),
            Content = "Strong leadership this sprint."
        };

        _followUpNoteRepository.GetByIdAsync(note.Id, Arg.Any<CancellationToken>())
            .Returns(note);

        var act = () => _service.ValidateNoteBelongsToMemberAsync(Guid.NewGuid(), note.Id, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("Note not found");
    }
}
