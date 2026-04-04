namespace ProMan.Application.Common.Settings;

public class AISettings
{
    public const string SectionName = "AISettings";

    public string Provider { get; set; } = "OpenAI";
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string[] Models { get; set; } = [];
    public int MaxRetries { get; set; } = 2;
    public int TimeoutSeconds { get; set; } = 60;
    public int RetryTimeoutSeconds { get; set; } = 90;
    public int CircuitBreakerThreshold { get; set; } = 5;
    public int CircuitBreakerWindowMinutes { get; set; } = 10;
    public int CircuitBreakerResetMinutes { get; set; } = 15;
}
// Analysis pipeline settings
