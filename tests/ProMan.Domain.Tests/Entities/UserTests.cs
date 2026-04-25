using FluentAssertions;
using ProMan.Domain.Entities;

namespace ProMan.Domain.Tests.Entities;

public class UserTests
{
    [Fact]
    public void NewUser_ShouldHaveEmptyCollections()
    {
        var user = new User();

        user.Projects.Should().BeEmpty();
        user.RefreshTokens.Should().BeEmpty();
        user.PasswordResetTokens.Should().BeEmpty();
        user.LoginAttempts.Should().BeEmpty();
    }

    [Fact]
    public void NewUser_ShouldHaveDefaultValues()
    {
        var user = new User();

        user.FullName.Should().BeEmpty();
        user.Email.Should().BeEmpty();
        user.PasswordHash.Should().BeEmpty();
        user.FailedLoginAttempts.Should().Be(0);
        user.AccountLockedUntil.Should().BeNull();
    }

    [Fact]
    public void User_ShouldAllowSettingAllProperties()
    {
        var id = Guid.NewGuid();
        var lockTime = DateTime.UtcNow.AddMinutes(15);

        var user = new User
        {
            Id = id,
            FullName = "John Doe",
            Email = "john@example.com",
            PasswordHash = "hashed_password",
            FailedLoginAttempts = 3,
            AccountLockedUntil = lockTime
        };

        user.Id.Should().Be(id);
        user.FullName.Should().Be("John Doe");
        user.Email.Should().Be("john@example.com");
        user.PasswordHash.Should().Be("hashed_password");
        user.FailedLoginAttempts.Should().Be(3);
        user.AccountLockedUntil.Should().Be(lockTime);
    }
}
