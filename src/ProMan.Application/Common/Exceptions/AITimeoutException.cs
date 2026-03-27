namespace ProMan.Application.Common.Exceptions;

public class AITimeoutException : AIException
{
    public AITimeoutException(string message = "The analysis service is taking too long to respond. Please try again in a few minutes")
        : base(message)
    {
    }

    public AITimeoutException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
