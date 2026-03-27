namespace ProMan.Application.Common.Exceptions;

public class AIInvalidResponseException : AIException
{
    public AIInvalidResponseException(string message = "The analysis service returned an invalid response. Please try again")
        : base(message)
    {
    }

    public AIInvalidResponseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
