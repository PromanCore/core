namespace ProMan.Application.Common.Settings;

public class SecuritySettings
{
    public const string SectionName = "SecuritySettings";

    public int BcryptCostFactor { get; set; } = 12;
    public int MaxFailedLoginAttempts { get; set; } = 5;
    public int LockoutDurationMinutes { get; set; } = 15;
    public int PasswordResetTokenExpirationMinutes { get; set; } = 15;
    public int PasswordResetRateLimitSeconds { get; set; } = 120;
}
