using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Notes.DTOs;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamMembers;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Notes.Commands.AddFollowUpNote;

public class AddFollowUpNoteCommandHandler : IRequestHandler<AddFollowUpNoteCommand, FollowUpNoteDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ITeamMemberAuthorizationService _teamMemberAuthorizationService;
    private readonly IFollowUpNoteRepository _followUpNoteRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public AddFollowUpNoteCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ITeamMemberAuthorizationService teamMemberAuthorizationService,
        IFollowUpNoteRepository followUpNoteRepository,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _teamMemberAuthorizationService = teamMemberAuthorizationService;
        _followUpNoteRepository = followUpNoteRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<FollowUpNoteDto> Handle(AddFollowUpNoteCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(
            request.ProjectId,
            userId,
            cancellationToken);
        var member = await _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(
            request.ProjectId,
            request.MemberId,
            cancellationToken);

        var note = new FollowUpNote
        {
            MemberId = member.Id,
            Title = TeamMembersContractMapper.NormalizeOptionalString(request.Title),
            Content = request.Content!.Trim()
        };

        await _followUpNoteRepository.AddAsync(note, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var description = string.IsNullOrWhiteSpace(note.Title)
            ? $"Follow-up note added for team member '{member.Name}'."
            : $"Follow-up note '{note.Title}' added for team member '{member.Name}'.";
        await _activityLogService.LogActivityAsync(
            project.Id,
            ActivityType.NoteAdded,
            description,
            userId,
            new
            {
                memberId = member.Id,
                memberName = member.Name,
                noteId = note.Id,
                noteTitle = note.Title
            });

        return note.ToDto();
    }
}
