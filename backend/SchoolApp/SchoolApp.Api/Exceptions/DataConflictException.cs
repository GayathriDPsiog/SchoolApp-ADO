namespace SchoolApp.Api.Exceptions;

public class DataConflictException : Exception
{
    public DataConflictException(string message, Exception? inner = null)
        : base(message, inner) { }
}