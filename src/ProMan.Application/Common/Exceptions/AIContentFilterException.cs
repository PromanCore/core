namespace ProMan.Application.Common.Exceptions;

public class AIContentFilterException : AIException
{
    public AIContentFilterException(string message = "The analysis request could not be processed. Please review your project data for any unusual content and try again")
        : base(message)
    {
    }
}
