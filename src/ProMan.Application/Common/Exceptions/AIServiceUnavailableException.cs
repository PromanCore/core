namespace ProMan.Application.Common.Exceptions;

public class AIServiceUnavailableException : AIException
{
    public AIServiceUnavailableException(string message = "The analysis service is currently unavailable. Please try again later")
        : base(message)
    {
    }

    public AIServiceUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
