using System.Net;
using System.Text;
using System.Security.Cryptography;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Infrastructure.Persistence.Context;
using ProMan.Infrastructure.Services.Email;

namespace ProMan.API.Tests;

public class PasswordResetContractTests
{
    [Fact]
    public async Task ForgotPassword_ShouldReturnSameResponseAndStoreHashedToken()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        const string email = "forgot-password@example.com";
        await AuthTestHelpers.RegisterAsync(client, email);

        var response = await client.PostAsync("/api/auth/forgot-password", AuthTestHelpers.CreateJsonContent(new
        {
            email
        }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["message"]!.GetValue<string>()
            .Should().Be("If an account with this email exists, a password reset link has been sent");

        var emailService = factory.Services.GetRequiredService<DevelopmentEmailService>();
        var sentEmail = emailService.SentEmails.Should().ContainSingle(record => record.ToEmail == email).Subject;
        sentEmail.ResetToken.Should().NotBeNullOrWhiteSpace();
        sentEmail.ResetLink.Should().Contain($"resetToken={sentEmail.ResetToken}");
        sentEmail.ResetLink.Should().Contain($"token={sentEmail.ResetToken}");

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var user = await dbContext.Users.SingleAsync(userRecord => userRecord.Email == email);
        var token = await dbContext.PasswordResetTokens.SingleAsync(resetToken => resetToken.UserId == user.Id);

        token.TokenHash.Should().NotBe(sentEmail.ResetToken);
        token.TokenHash.Should().Be(HashToken(sentEmail.ResetToken));
        token.IsUsed.Should().BeFalse();
    }

    [Fact]
    public async Task ForgotPassword_WithUnknownEmail_ShouldReturnSameSuccessResponse()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/auth/forgot-password", AuthTestHelpers.CreateJsonContent(new
        {
            email = "unknown@example.com"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["message"]!.GetValue<string>()
            .Should().Be("If an account with this email exists, a password reset link has been sent");
    }

    [Fact]
    public async Task ForgotPassword_WithInvalidEmail_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/auth/forgot-password", AuthTestHelpers.CreateJsonContent(new
        {
            email = "invalid-email"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Please provide a valid email address");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("email");
    }

    [Fact]
    public async Task ForgotPassword_WhenRateLimited_ShouldReturnContract429()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        const string email = "rate-limit@example.com";
        await AuthTestHelpers.RegisterAsync(client, email);

        var firstResponse = await client.PostAsync("/api/auth/forgot-password", AuthTestHelpers.CreateJsonContent(new
        {
            email
        }));
        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var secondResponse = await client.PostAsync("/api/auth/forgot-password", AuthTestHelpers.CreateJsonContent(new
        {
            email
        }));

        secondResponse.StatusCode.Should().Be((HttpStatusCode)429);

        var json = await AuthTestHelpers.ReadJsonAsync(secondResponse);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Please wait before requesting another password reset");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task ForgotPassword_NewRequestShouldInvalidatePreviousUnusedTokens()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        const string email = "invalidate-tokens@example.com";
        await AuthTestHelpers.RegisterAsync(client, email);

        var emailService = factory.Services.GetRequiredService<DevelopmentEmailService>();

        var firstResponse = await client.PostAsync("/api/auth/forgot-password", AuthTestHelpers.CreateJsonContent(new
        {
            email
        }));
        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var token = await dbContext.PasswordResetTokens.SingleAsync();
            token.CreatedAt = DateTime.UtcNow.AddMinutes(-5);
            await dbContext.SaveChangesAsync();
        }

        var secondResponse = await client.PostAsync("/api/auth/forgot-password", AuthTestHelpers.CreateJsonContent(new
        {
            email
        }));
        secondResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        await using var verificationScope = factory.Services.CreateAsyncScope();
        var verificationDbContext = verificationScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var tokens = await verificationDbContext.PasswordResetTokens
            .OrderBy(token => token.CreatedAt)
            .ToListAsync();

        tokens.Should().HaveCount(2);
        tokens[0].IsUsed.Should().BeTrue();
        tokens[1].IsUsed.Should().BeFalse();
        emailService.SentEmails.Should().HaveCount(2);
    }

    [Fact]
    public async Task ResetPassword_ShouldMatchContractAndResetSecurityState()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        const string email = "reset-password@example.com";
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, email);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var user = await dbContext.Users.SingleAsync(userRecord => userRecord.Id == session.UserId);
            user.FailedLoginAttempts = 5;
            user.AccountLockedUntil = DateTime.UtcNow.AddMinutes(15);
            await dbContext.SaveChangesAsync();
        }

        var forgotResponse = await client.PostAsync("/api/auth/forgot-password", AuthTestHelpers.CreateJsonContent(new
        {
            email
        }));
        forgotResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var emailService = factory.Services.GetRequiredService<DevelopmentEmailService>();
        var resetToken = emailService.SentEmails.Single(record => record.ToEmail == email).ResetToken;

        var resetResponse = await client.PostAsync("/api/auth/reset-password", AuthTestHelpers.CreateJsonContent(new
        {
            resetToken,
            newPassword = "NewSecure@Pass789",
            confirmNewPassword = "NewSecure@Pass789"
        }));

        resetResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var resetJson = await AuthTestHelpers.ReadJsonAsync(resetResponse);
        resetJson["data"]!["message"]!.GetValue<string>()
            .Should().Be("Password has been reset successfully. Please log in with your new password");

        var refreshResponse = await client.PostAsync("/api/auth/refresh", AuthTestHelpers.CreateJsonContent(new
        {
            refreshToken = session.RefreshToken
        }));
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var oldLoginResponse = await client.PostAsync("/api/auth/login", AuthTestHelpers.CreateJsonContent(new
        {
            email,
            password = "SecureP@ss123"
        }));
        oldLoginResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var newLoginResponse = await client.PostAsync("/api/auth/login", AuthTestHelpers.CreateJsonContent(new
        {
            email,
            password = "NewSecure@Pass789"
        }));
        newLoginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        await using var verificationScope = factory.Services.CreateAsyncScope();
        var verificationDbContext = verificationScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userAfterReset = await verificationDbContext.Users.SingleAsync(userRecord => userRecord.Id == session.UserId);
        var tokenAfterReset = await verificationDbContext.PasswordResetTokens.SingleAsync();

        userAfterReset.FailedLoginAttempts.Should().Be(0);
        userAfterReset.AccountLockedUntil.Should().BeNull();
        tokenAfterReset.IsUsed.Should().BeTrue();
    }

    [Fact]
    public async Task ResetPassword_WithTokenAlias_ShouldMatchContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        const string email = "reset-password-token-alias@example.com";
        await AuthTestHelpers.RegisterAsync(client, email);

        var forgotResponse = await client.PostAsync("/api/auth/forgot-password", AuthTestHelpers.CreateJsonContent(new
        {
            email
        }));
        forgotResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var emailService = factory.Services.GetRequiredService<DevelopmentEmailService>();
        var resetToken = emailService.SentEmails.Single(record => record.ToEmail == email).ResetToken;

        var resetResponse = await client.PostAsync("/api/auth/reset-password", AuthTestHelpers.CreateJsonContent(new
        {
            token = resetToken,
            newPassword = "Alias@Pass789",
            confirmNewPassword = "Alias@Pass789"
        }));

        resetResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var resetJson = await AuthTestHelpers.ReadJsonAsync(resetResponse);
        resetJson["data"]!["message"]!.GetValue<string>()
            .Should().Be("Password has been reset successfully. Please log in with your new password");
    }

    [Fact]
    public async Task ResetPassword_WithInvalidToken_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/auth/reset-password", AuthTestHelpers.CreateJsonContent(new
        {
            resetToken = "invalid-token",
            newPassword = "NewSecure@Pass789",
            confirmNewPassword = "NewSecure@Pass789"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Invalid or expired reset token");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task ResetPassword_WithExpiredToken_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        const string email = "expired-reset@example.com";
        await AuthTestHelpers.RegisterAsync(client, email);

        var forgotResponse = await client.PostAsync("/api/auth/forgot-password", AuthTestHelpers.CreateJsonContent(new
        {
            email
        }));
        forgotResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var emailService = factory.Services.GetRequiredService<DevelopmentEmailService>();
        var token = emailService.SentEmails.Single(record => record.ToEmail == email).ResetToken;

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var resetToken = await dbContext.PasswordResetTokens.SingleAsync();
            resetToken.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await dbContext.SaveChangesAsync();
        }

        var response = await client.PostAsync("/api/auth/reset-password", AuthTestHelpers.CreateJsonContent(new
        {
            resetToken = token,
            newPassword = "NewSecure@Pass789",
            confirmNewPassword = "NewSecure@Pass789"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Invalid or expired reset token");
    }

    [Fact]
    public async Task ResetPassword_WithUsedToken_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        const string email = "used-reset@example.com";
        await AuthTestHelpers.RegisterAsync(client, email);

        var forgotResponse = await client.PostAsync("/api/auth/forgot-password", AuthTestHelpers.CreateJsonContent(new
        {
            email
        }));
        forgotResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var emailService = factory.Services.GetRequiredService<DevelopmentEmailService>();
        var token = emailService.SentEmails.Single(record => record.ToEmail == email).ResetToken;

        var firstResetResponse = await client.PostAsync("/api/auth/reset-password", AuthTestHelpers.CreateJsonContent(new
        {
            resetToken = token,
            newPassword = "NewSecure@Pass789",
            confirmNewPassword = "NewSecure@Pass789"
        }));
        firstResetResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var secondResetResponse = await client.PostAsync("/api/auth/reset-password", AuthTestHelpers.CreateJsonContent(new
        {
            resetToken = token,
            newPassword = "Another@Pass123",
            confirmNewPassword = "Another@Pass123"
        }));

        secondResetResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(secondResetResponse);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Invalid or expired reset token");
    }

    [Fact]
    public async Task ResetPassword_WithMismatchedConfirmation_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/auth/reset-password", AuthTestHelpers.CreateJsonContent(new
        {
            resetToken = "any-token",
            newPassword = "NewSecure@Pass789",
            confirmNewPassword = "Different@Pass789"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Password and confirmation do not match");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("confirmNewPassword");
    }

    [Fact]
    public async Task ResetPassword_WithWeakPassword_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/auth/reset-password", AuthTestHelpers.CreateJsonContent(new
        {
            resetToken = "any-token",
            newPassword = "lowercaseonly",
            confirmNewPassword = "lowercaseonly"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Password does not meet strength requirements");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("newPassword");
    }

    private static string HashToken(string rawToken)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hashBytes);
    }
}
