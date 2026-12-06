namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>Serializes long-running checkout and recovery workflows for one cart.</summary>
public interface ICartMutationLock
{
    /// <summary>Acquires the cart workflow lease.</summary>
    Task<ICartMutationLockLease> AcquireAsync(string customerId, CancellationToken cancellationToken = default);
}

/// <summary>Represents a renewable customer-scoped cart workflow lease.</summary>
public interface ICartMutationLockLease : IAsyncDisposable
{
    /// <summary>Throws if the lease has expired or could not be renewed.</summary>
    Task EnsureValidAsync();
}

/// <summary>Indicates that a customer's cart workflow lease could not be acquired or renewed.</summary>
public sealed class CartMutationLockUnavailableException : InvalidOperationException
{
    /// <summary>Creates a lease-unavailable exception.</summary>
    public CartMutationLockUnavailableException(Exception? innerException = null)
        : base("This cart is being updated by another request. Retry shortly.", innerException)
    {
    }
}
