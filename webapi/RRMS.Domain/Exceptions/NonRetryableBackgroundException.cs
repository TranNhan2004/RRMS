namespace RRMS.Domain.Exceptions;

public sealed class NonRetryableBackgroundException : Exception
{
    public NonRetryableBackgroundException(string message) : base(message)
    {
    }
}
