using ProMan.Application.Common.Models;

namespace ProMan.Application.Common.Exceptions;

public class ApiException : Exception
{
    public int StatusCode { get; }
    public int Code { get; }
    public IReadOnlyList<ApiErrorDetail> Details { get; }

    public ApiException(
        int statusCode,
        string message,
        IEnumerable<ApiErrorDetail>? details = null,
        int? code = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        Code = code ?? statusCode;
        Details = details?.ToArray() ?? Array.Empty<ApiErrorDetail>();
    }
}
