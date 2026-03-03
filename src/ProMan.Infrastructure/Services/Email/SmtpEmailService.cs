using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;

namespace ProMan.Infrastructure.Services.Email;

public class SmtpEmailService : IEmailService
{
    private readonly EmailSettings _emailSettings;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(
        IOptions<EmailSettings> emailSettings,
        ILogger<SmtpEmailService> logger)
    {
        _emailSettings = emailSettings.Value;
        _logger = logger;
    }

    public async Task SendPasswordResetEmailAsync(string toEmail, string resetToken)
    {
        ValidateConfiguration();

        var fromAddress = string.IsNullOrWhiteSpace(_emailSettings.FromAddress)
            ? _emailSettings.SmtpUsername
            : _emailSettings.FromAddress;
        var resetLink = PasswordResetEmailComposer.BuildResetLink(_emailSettings, resetToken);

        _logger.LogInformation(
            "Sending password reset email to {Email} via SMTP {Host}:{Port}",
            toEmail,
            _emailSettings.SmtpHost,
            _emailSettings.SmtpPort);

        using var smtpClient = new SmtpClient(_emailSettings.SmtpHost, _emailSettings.SmtpPort)
        {
            EnableSsl = _emailSettings.SmtpUseSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        if (!string.IsNullOrWhiteSpace(_emailSettings.SmtpUsername))
        {
            smtpClient.Credentials = new NetworkCredential(_emailSettings.SmtpUsername, _emailSettings.SmtpPassword);
        }

        using var message = new MailMessage
        {
            From = new MailAddress(fromAddress, _emailSettings.FromName),
            Subject = "ProMan Password Reset",
            Body = PasswordResetEmailComposer.BuildPlainTextBody(resetLink),
            IsBodyHtml = false
        };

        message.To.Add(toEmail);

        try
        {
            await smtpClient.SendMailAsync(message);
            _logger.LogInformation("Password reset email sent to {Email}", toEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send password reset email to {Email}", toEmail);
            throw;
        }
    }

    private void ValidateConfiguration()
    {
        var missingSettings = new List<string>();

        if (string.IsNullOrWhiteSpace(_emailSettings.SmtpHost))
            missingSettings.Add($"{EmailSettings.SectionName}:SmtpHost");

        if (_emailSettings.SmtpPort <= 0)
            missingSettings.Add($"{EmailSettings.SectionName}:SmtpPort");

        if (string.IsNullOrWhiteSpace(_emailSettings.PasswordResetBaseUrl))
            missingSettings.Add($"{EmailSettings.SectionName}:PasswordResetBaseUrl");

        if (string.IsNullOrWhiteSpace(_emailSettings.FromAddress)
            && string.IsNullOrWhiteSpace(_emailSettings.SmtpUsername))
        {
            missingSettings.Add($"{EmailSettings.SectionName}:FromAddress or {EmailSettings.SectionName}:SmtpUsername");
        }

        if (!string.IsNullOrWhiteSpace(_emailSettings.SmtpUsername)
            && string.IsNullOrWhiteSpace(_emailSettings.SmtpPassword))
        {
            missingSettings.Add($"{EmailSettings.SectionName}:SmtpPassword");
        }

        if (missingSettings.Count > 0)
        {
            throw new InvalidOperationException(
                $"SMTP email configuration is incomplete. Missing: {string.Join(", ", missingSettings)}");
        }
    }
}
