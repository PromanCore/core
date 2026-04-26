using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Auth.Commands.UpdateProfile;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Auth.Handlers;

public class UpdateProfileCommandHandlerTests
{
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly UpdateProfileCommandHandler _handler;
    private readonly User _testUser;

    public UpdateProfileCommandHandlerTests()
    {
        _handler = new UpdateProfileCommandHandler(_currentUserService, _userRepository, _unitOfWork);

        _testUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Original Name",
            Email = "original@example.com"
        };
        _currentUserService.UserId.Returns(_testUser.Id);
    }

    [Fact]
    public async Task Handle_Given_NewFullName_Should_UpdateFullName()
    {
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);

        var command = new UpdateProfileCommand { FullName = "New Name" };
        var result = await _handler.Handle(command, CancellationToken.None);

        result.FullName.Should().Be("New Name");
        _userRepository.Received(1).Update(_testUser);
    }

    [Fact]
    public async Task Handle_Given_NewEmail_Should_UpdateEmailNormalized()
    {
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _userRepository.ExistsWithEmailExcludingUserAsync("new@example.com", _testUser.Id, Arg.Any<CancellationToken>())
            .Returns(false);

        var command = new UpdateProfileCommand { Email = "  New@Example.COM  " };
        var result = await _handler.Handle(command, CancellationToken.None);

        result.Email.Should().Be("new@example.com");
    }

    [Fact]
    public async Task Handle_Given_DuplicateEmail_Should_ThrowApiException()
    {
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _userRepository.ExistsWithEmailExcludingUserAsync("taken@example.com", _testUser.Id, Arg.Any<CancellationToken>())
            .Returns(true);

        var command = new UpdateProfileCommand { Email = "taken@example.com" };
        var act = () => _handler.Handle(command, CancellationToken.None);

        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task Handle_Given_UnauthenticatedUser_Should_ThrowUnauthorizedException()
    {
        _currentUserService.UserId.Returns((Guid?)null);

        var command = new UpdateProfileCommand { FullName = "New Name" };
        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task Handle_Given_BothFieldsProvided_Should_UpdateBoth()
    {
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _userRepository.ExistsWithEmailExcludingUserAsync("new@example.com", _testUser.Id, Arg.Any<CancellationToken>())
            .Returns(false);

        var command = new UpdateProfileCommand { FullName = "Updated Name", Email = "new@example.com" };
        var result = await _handler.Handle(command, CancellationToken.None);

        result.FullName.Should().Be("Updated Name");
        result.Email.Should().Be("new@example.com");
    }
}
