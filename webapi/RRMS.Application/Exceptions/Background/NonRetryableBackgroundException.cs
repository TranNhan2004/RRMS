namespace RRMS.Application.Exceptions.Background;

public sealed class NonRetryableBackgroundException : Exception
{
    public NonRetryableBackgroundException(string message) : base(message)
    {
    }
}
