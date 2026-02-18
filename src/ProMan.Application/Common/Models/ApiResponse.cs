namespace ProMan.Application.Common.Models;

public class ApiResponse<T>
{
    public T Data { get; set; } = default!;
    public Dictionary<string, object> Meta { get; set; } = new();

    public static ApiResponse<T> Success(T data, Dictionary<string, object>? meta = null)
    {
        return new ApiResponse<T>
        {
            Data = data,
            Meta = meta ?? new Dictionary<string, object>()
        };
    }
}
