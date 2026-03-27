namespace ProMan.Application.Common.Exceptions;

public class AIModelUnavailableException : AIServiceUnavailableException
{
    public AIModelUnavailableException(string model)
        : base($"The configured AI model '{model}' is not available.")
    {
    }
}
