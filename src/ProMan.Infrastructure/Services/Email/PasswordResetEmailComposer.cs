using ProMan.Application.Common.Settings;

namespace ProMan.Infrastructure.Services.Email;

internal static class PasswordResetEmailComposer
{
    public static string BuildResetLink(EmailSettings emailSettings, string resetToken)
    {
        if (string.IsNullOrWhiteSpace(emailSettings.PasswordResetBaseUrl))
            throw new InvalidOperationException(
                $"{EmailSettings.SectionName}:PasswordResetBaseUrl must be configured to send password reset emails.");

        var baseUrl = emailSettings.PasswordResetBaseUrl.Trim();
        var separator = baseUrl.Contains('?', StringComparison.Ordinal) ? "&" : "?";
        var encodedToken = Uri.EscapeDataString(resetToken);

        return $"{baseUrl}{separator}resetToken={encodedToken}&token={encodedToken}";
    }

    public static string BuildPlainTextBody(string resetLink)
    {
        return $"""
                We received a request to reset your ProMan password.

                Use the link below to choose a new password:
                {resetLink}

                If you did not request a password reset, you can ignore this email.
                """;
    }
}
