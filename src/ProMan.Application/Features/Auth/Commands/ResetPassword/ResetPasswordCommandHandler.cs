using System.Security.Cryptography;
using System.Text;
using MediatR;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Auth.DTOs;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Auth.Commands.ResetPassword;

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, MessageResponseDto>
{
    private readonly IPasswordResetTokenRepository _passwordResetTokenRepository;
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly SecuritySettings _securitySettings;

    public ResetPasswordCommandHandler(
        IPasswordResetTokenRepository passwordResetTokenRepository,
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        IOptions<SecuritySettings> securitySettings)
    {
        _passwordResetTokenRepository = passwordResetTokenRepository;
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
        _securitySettings = securitySettings.Value;
    }

    public async Task<MessageResponseDto> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var rawToken = GetProvidedResetToken(request);
        var tokenHash = HashToken(rawToken);
        var resetToken = await _passwordResetTokenRepository.FindByTokenHashAsync(tokenHash, cancellationToken);

        if (resetToken is null || resetToken.ExpiresAt <= DateTime.UtcNow)
            throw new ApiException(400, "Invalid or expired reset token");

        var user = await _userRepository.GetByIdAsync(resetToken.UserId, cancellationToken);
        if (user is null)
            throw new ApiException(400, "Invalid or expired reset token");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, _securitySettings.BcryptCostFactor);
        user.FailedLoginAttempts = 0;
        user.AccountLockedUntil = null;
        _userRepository.Update(user);

        resetToken.IsUsed = true;
        _passwordResetTokenRepository.Update(resetToken);

        await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new MessageResponseDto
        {
            Message = "Password has been reset successfully. Please log in with your new password"
        };
    }

    private static string HashToken(string rawToken)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hashBytes);
    }

    private static string GetProvidedResetToken(ResetPasswordCommand request)
    {
        return string.IsNullOrWhiteSpace(request.ResetToken)
            ? request.Token
            : request.ResetToken;
    }
}
