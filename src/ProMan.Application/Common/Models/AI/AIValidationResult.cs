namespace ProMan.Application.Common.Models.AI;

public class AIValidationResult<T>
{
    public bool IsValid { get; set; }
    public T? ParsedResult { get; set; }
    public bool IsPartialResponse { get; set; }
    public int ValidFieldCount { get; set; }
    public int TotalExpectedFields { get; set; }
    public List<string> ValidationErrors { get; set; } = [];
}
