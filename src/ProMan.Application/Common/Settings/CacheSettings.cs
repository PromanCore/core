namespace ProMan.Application.Common.Settings;

public class CacheSettings
{
    public const string SectionName = "CacheSettings";

    public string Provider { get; set; } = "InMemory";
    public string RedisConnectionString { get; set; } = string.Empty;
    public int DashboardCacheTTLSeconds { get; set; } = 60;
}
