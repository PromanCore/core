namespace ProMan.Application.Common.Models.AI;

public class AIApiResponse
{
    public string RawResponse { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string? FinishReason { get; set; }
    public string? DataSourcesUsed { get; set; }
}
// AI API responses
