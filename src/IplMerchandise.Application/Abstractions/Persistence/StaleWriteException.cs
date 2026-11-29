namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>Indicates that a conditional write used an obsolete entity ETag.</summary>
public sealed class StaleWriteException : Exception
{
    /// <summary>Creates a stale-write exception.</summary>
    public StaleWriteException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
