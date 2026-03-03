using System.Security.Cryptography;
using System.Text;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Auth.DTOs;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Auth.Commands.RequestPasswordReset;

public class RequestPasswordResetCommandHandler : IRequestHandler<RequestPasswordResetCommand, MessageResponseDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordResetTokenRepository _passwordResetTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailService _emailService;
    private readonly ILogger<RequestPasswordResetCommandHandler> _logger;
    private readonly SecuritySettings _securitySettings;

    public RequestPasswordResetCommandHandler(
        IUserRepository userRepository,
        IPasswordResetTokenRepository passwordResetTokenRepository,
        IUnitOfWork unitOfWork,
        IEmailService emailService,
        ILogger<RequestPasswordResetCommandHandler> logger,
        IOptions<SecuritySettings> securitySettings)
    {
        _userRepository = userRepository;
        _passwordResetTokenRepository = passwordResetTokenRepository;
        _unitOfWork = unitOfWork;
        _emailService = emailService;
        _logger = logger;
        _securitySettings = securitySettings.Value;
    }

    public async Task<MessageResponseDto> Handle(RequestPasswordResetCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var isRateLimited = await _passwordResetTokenRepository.HasRecentRequestForEmailAsync(
            normalizedEmail,
            _securitySettings.PasswordResetRateLimitSeconds,
            cancellationToken);

        if (isRateLimited)
            throw new ApiException(429, "Please wait before requesting another password reset");

        var user = await _userRepository.FindByEmailAsync(normalizedEmail, cancellationToken);
        if (user is not null)
        {
            var resetToken = GenerateResetToken();
            var tokenHash = HashToken(resetToken);

            await _passwordResetTokenRepository.InvalidateAllForUserAsync(user.Id, cancellationToken);
            await _passwordResetTokenRepository.AddAsync(new PasswordResetToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddMinutes(_securitySettings.PasswordResetTokenExpirationMinutes),
                IsUsed = false
            }, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            try
            {
                _logger.LogInformation("Attempting to send password reset email to {Email}", user.Email);
                await _emailService.SendPasswordResetEmailAsync(user.Email, resetToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Password reset email could not be sent to {Email}. Returning the generic forgot-password response.",
                    user.Email);
            }
        }

        return new MessageResponseDto
        {
            Message = "If an account with this email exists, a password reset link has been sent"
        };
    }

    private static string GenerateResetToken()
    {
        var randomBytes = new byte[32];
        RandomNumberGenerator.Fill(randomBytes);
        return Convert.ToBase64String(randomBytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string HashToken(string rawToken)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hashBytes);
    }
}
