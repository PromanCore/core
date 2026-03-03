using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;

namespace ProMan.Infrastructure.Services.Email;

public class DevelopmentEmailService : IEmailService
{
    private readonly ILogger<DevelopmentEmailService> _logger;
    private readonly EmailSettings _emailSettings;
    private readonly ConcurrentQueue<SentPasswordResetEmail> _sentEmails = new();

    public DevelopmentEmailService(
        ILogger<DevelopmentEmailService> logger,
        IOptions<EmailSettings> emailSettings)
    {
        _logger = logger;
        _emailSettings = emailSettings.Value;
    }

    public IReadOnlyCollection<SentPasswordResetEmail> SentEmails => _sentEmails.ToArray();

    public Task SendPasswordResetEmailAsync(string toEmail, string resetToken)
    {
        var resetLink = PasswordResetEmailComposer.BuildResetLink(_emailSettings, resetToken);

        _logger.LogInformation("Captured password reset email for {Email}. Link: {ResetLink}", toEmail, resetLink);
        _sentEmails.Enqueue(new SentPasswordResetEmail(toEmail, resetToken, resetLink, DateTime.UtcNow));
        return Task.CompletedTask;
    }
}

public record SentPasswordResetEmail(string ToEmail, string ResetToken, string ResetLink, DateTime SentAt);
