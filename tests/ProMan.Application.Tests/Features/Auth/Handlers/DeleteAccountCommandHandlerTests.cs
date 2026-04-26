using FluentAssertions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Auth.Commands.DeleteAccount;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Auth.Handlers;

public class DeleteAccountCommandHandlerTests
{
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
    private readonly IPasswordResetTokenRepository _passwordResetTokenRepository = Substitute.For<IPasswordResetTokenRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly DeleteAccountCommandHandler _handler;
    private readonly User _testUser;

    public DeleteAccountCommandHandlerTests()
    {
        _handler = new DeleteAccountCommandHandler(
            _currentUserService, _userRepository, _refreshTokenRepository,
            _passwordResetTokenRepository, _unitOfWork);

        _testUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Test User",
            Email = "test@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("StrongP@ss1", 4)
        };

        _currentUserService.UserId.Returns(_testUser.Id);
    }

    [Fact]
    public async Task Handle_Given_ValidRequest_Should_DeleteUserAndPersistChanges()
    {
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);

        var command = new DeleteAccountCommand
        {
            Password = "StrongP@ss1",
            ConfirmationPhrase = "DELETE MY ACCOUNT"
        };

        await _handler.Handle(command, CancellationToken.None);

        await _refreshTokenRepository.Received(1).RevokeAllForUserAsync(_testUser.Id, Arg.Any<CancellationToken>());
        await _passwordResetTokenRepository.Received(1).InvalidateAllForUserAsync(_testUser.Id, Arg.Any<CancellationToken>());
        _userRepository.Received(1).Delete(_testUser);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().CommitTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().RollbackTransactionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Given_UnauthenticatedUser_Should_ThrowUnauthorizedException()
    {
        _currentUserService.UserId.Returns((Guid?)null);

        var command = new DeleteAccountCommand
        {
            Password = "StrongP@ss1",
            ConfirmationPhrase = "DELETE MY ACCOUNT"
        };

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task Handle_Given_UserNotFound_Should_ThrowNotFoundException()
    {
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var command = new DeleteAccountCommand
        {
            Password = "StrongP@ss1",
            ConfirmationPhrase = "DELETE MY ACCOUNT"
        };

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_Given_WrongPassword_Should_ThrowUnauthorizedException()
    {
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);

        var command = new DeleteAccountCommand
        {
            Password = "WrongPassword1!",
            ConfirmationPhrase = "DELETE MY ACCOUNT"
        };

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>()
            .WithMessage("Password is incorrect");
    }

    [Fact]
    public async Task Handle_Given_SaveChangesFailure_Should_RethrowWithoutManualRollback()
    {
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new Exception("DB error"));

        var command = new DeleteAccountCommand
        {
            Password = "StrongP@ss1",
            ConfirmationPhrase = "DELETE MY ACCOUNT"
        };

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<Exception>();
        await _unitOfWork.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().CommitTransactionAsync(Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().RollbackTransactionAsync(Arg.Any<CancellationToken>());
    }
}
