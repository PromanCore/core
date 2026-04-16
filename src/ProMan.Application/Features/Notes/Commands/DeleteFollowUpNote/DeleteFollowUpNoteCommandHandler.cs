using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Notes.DTOs;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Notes.Commands.DeleteFollowUpNote;

public class DeleteFollowUpNoteCommandHandler : IRequestHandler<DeleteFollowUpNoteCommand, NoteActionMessageDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ITeamMemberAuthorizationService _teamMemberAuthorizationService;
    private readonly IFollowUpNoteRepository _followUpNoteRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteFollowUpNoteCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ITeamMemberAuthorizationService teamMemberAuthorizationService,
        IFollowUpNoteRepository followUpNoteRepository,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _teamMemberAuthorizationService = teamMemberAuthorizationService;
        _followUpNoteRepository = followUpNoteRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<NoteActionMessageDto> Handle(DeleteFollowUpNoteCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);
        await _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(
            request.ProjectId,
            request.MemberId,
            cancellationToken);
        var note = await _teamMemberAuthorizationService.ValidateNoteBelongsToMemberAsync(
            request.MemberId,
            request.NoteId,
            cancellationToken);

        _followUpNoteRepository.Delete(note);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new NoteActionMessageDto
        {
            Message = "Note deleted successfully"
        };
    }
}
