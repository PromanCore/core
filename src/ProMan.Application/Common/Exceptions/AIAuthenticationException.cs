namespace ProMan.Application.Common.Exceptions;

public class AIAuthenticationException : AIException
{
    public AIAuthenticationException(string message = "The analysis service is currently unavailable. Please try again later")
        : base(message)
    {
    }
}
