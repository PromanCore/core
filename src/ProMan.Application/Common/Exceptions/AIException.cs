namespace ProMan.Application.Common.Exceptions;

public abstract class AIException : Exception
{
    protected AIException(string message) : base(message)
    {
    }

    protected AIException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
