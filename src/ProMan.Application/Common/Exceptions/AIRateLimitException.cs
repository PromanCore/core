namespace ProMan.Application.Common.Exceptions;

public class AIRateLimitException : AIException
{
    public AIRateLimitException(string message = "The analysis service is currently busy. Please try again in a few minutes")
        : base(message)
    {
    }
}
