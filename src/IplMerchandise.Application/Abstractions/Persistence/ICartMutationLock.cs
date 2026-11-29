namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>
/// Serializes mutations to a customer's cart across application instances.
/// </summary>
public interface ICartMutationLock
{
    /// <summary>
    /// Acquires the customer's cart mutation lock.
    /// </summary>
    Task<IAsyncDisposable> AcquireAsync(
        string customerId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Indicates that a customer's cart remained locked until the acquisition timeout.
/// </summary>
public sealed class CartMutationLockUnavailableException()
    : InvalidOperationException("This cart is being updated by another request. Retry shortly.");
