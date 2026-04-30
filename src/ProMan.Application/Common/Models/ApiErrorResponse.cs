namespace ProMan.Application.Common.Models;

public class ApiErrorResponse
{
    public ApiError Error { get; set; } = new();
}

public class ApiError
{
    public int Code { get; set; }
    public string Message { get; set; } = string.Empty;
    public IReadOnlyList<ApiErrorDetail> Details { get; set; } = Array.Empty<ApiErrorDetail>();
}

public class ApiErrorDetail
{
    public string Field { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
// API Error formatting
