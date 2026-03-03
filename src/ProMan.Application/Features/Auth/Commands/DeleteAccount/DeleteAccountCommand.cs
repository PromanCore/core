using MediatR;

namespace ProMan.Application.Features.Auth.Commands.DeleteAccount;

public class DeleteAccountCommand : IRequest<Unit>
{
    public string Password { get; set; } = string.Empty;
    public string ConfirmationPhrase { get; set; } = string.Empty;
}
