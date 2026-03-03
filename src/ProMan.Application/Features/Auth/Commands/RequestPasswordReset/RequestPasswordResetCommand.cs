using MediatR;
using ProMan.Application.Features.Auth.DTOs;

namespace ProMan.Application.Features.Auth.Commands.RequestPasswordReset;

public class RequestPasswordResetCommand : IRequest<MessageResponseDto>
{
    public string Email { get; set; } = string.Empty;
}
