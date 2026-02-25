using MediatR;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Auth.DTOs;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Auth.Commands.Login;

public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponseDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IFailedLoginAttemptRepository _failedLoginAttemptRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly SecuritySettings _securitySettings;

    public LoginCommandHandler(
        IUserRepository userRepository,
        IFailedLoginAttemptRepository failedLoginAttemptRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        IJwtTokenService jwtTokenService,
        IOptions<JwtSettings> jwtSettings,
        IOptions<SecuritySettings> securitySettings)
    {
        _userRepository = userRepository;
        _failedLoginAttemptRepository = failedLoginAttemptRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
        _jwtTokenService = jwtTokenService;
        _jwtSettings = jwtSettings.Value;
        _securitySettings = securitySettings.Value;
    }

    public async Task<LoginResponseDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        // Step 1: Look up user
        var user = await _userRepository.FindByEmailAsync(email, cancellationToken);
        if (user is null)
            throw new UnauthorizedException("Invalid email or password");

        // Step 2: Check account lockout via sliding window
        var recentAttempts = await _failedLoginAttemptRepository.GetRecentAttemptsCountAsync(
            user.Id, _securitySettings.LockoutDurationMinutes, cancellationToken);

        if (recentAttempts >= _securitySettings.MaxFailedLoginAttempts)
            throw new AccountLockedException(_securitySettings.LockoutDurationMinutes);

        // Step 3: Verify password
        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            // Record failed attempt
            await _failedLoginAttemptRepository.AddAttemptAsync(user.Id, null, cancellationToken);

            // Check if this attempt triggers lockout
            var attemptsAfter = recentAttempts + 1;
            if (attemptsAfter >= _securitySettings.MaxFailedLoginAttempts)
            {
                user.AccountLockedUntil = DateTime.UtcNow.AddMinutes(_securitySettings.LockoutDurationMinutes);
                _userRepository.Update(user);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Invalid email or password");
        }

        // Step 4: Successful login — reset failed attempts
        user.FailedLoginAttempts = 0;
        user.AccountLockedUntil = null;
        _userRepository.Update(user);

        // Step 5: Generate tokens
        string accessToken;
        string refreshTokenValue;

        try
        {
            accessToken = _jwtTokenService.GenerateAccessToken(user);
            refreshTokenValue = _jwtTokenService.GenerateRefreshToken();
        }
        catch (Exception ex)
        {
            throw new ApiException(500, "Authentication service unavailable. Please try again", innerException: ex);
        }

        var refreshTokenExpiry = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);

        var refreshToken = new Domain.Entities.RefreshToken
        {
            Id = Guid.NewGuid(),
            TokenValue = refreshTokenValue,
            UserId = user.Id,
            ExpiresAt = refreshTokenExpiry,
            IsRevoked = false
        };

        await _refreshTokenRepository.AddAsync(refreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new LoginResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshTokenValue,
            AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            User = new AuthenticatedUserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email
            }
        };
    }
}
