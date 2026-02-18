using ProMan.Application.Common.Models;

namespace ProMan.Application.Common.Exceptions;

public class BadRequestException : ApiException
{
    public BadRequestException(string message, IEnumerable<ApiErrorDetail>? details = null)
        : base(400, message, details)
    {
    }
}
