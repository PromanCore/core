namespace ProMan.Application.Common.Settings;

public class ActivityLogSettings
{
    public const string SectionName = "ActivityLogSettings";

    public int RetentionDays { get; set; } = 90;
    public TimeSpan RetentionRunTimeUtc { get; set; } = new(2, 0, 0);
}
