using MediatR;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Auth.DTOs;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Auth.Commands.ChangePassword;

public class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommand, MessageResponseDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly SecuritySettings _securitySettings;

    public ChangePasswordCommandHandler(
        ICurrentUserService currentUserService,
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        IOptions<SecuritySettings> securitySettings)
    {
        _currentUserService = currentUserService;
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
        _securitySettings = securitySettings.Value;
    }

    public async Task<MessageResponseDto> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
            throw new ApiException(404, "User profile not found");

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedException("Current password is incorrect");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, _securitySettings.BcryptCostFactor);
        _userRepository.Update(user);

        await _refreshTokenRepository.RevokeAllForUserAsync(userId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new MessageResponseDto
        {
            Message = "Password changed successfully. Please log in again with your new password"
        };
    }
}
