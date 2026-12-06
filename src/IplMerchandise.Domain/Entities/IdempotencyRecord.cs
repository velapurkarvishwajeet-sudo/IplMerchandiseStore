using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents a durable idempotency record for an application operation.
/// </summary>
public sealed class IdempotencyRecord
{
    /// <summary>
    /// Gets the record identifier.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the customer identifier.
    /// </summary>
    public string CustomerId { get; }

    /// <summary>
    /// Gets the operation-specific idempotency key.
    /// </summary>
    public string IdempotencyKey { get; }

    /// <summary>Gets the operation type associated with this key.</summary>
    public IdempotencyOperation Operation { get; }

    /// <summary>Gets the persistence ETag used for conditional state transitions.</summary>
    public string? ETag { get; private set; }

    /// <summary>
    /// Gets the SHA-256 request fingerprint.
    /// </summary>
    public string RequestFingerprint { get; }

    /// <summary>
    /// Gets the operation status.
    /// </summary>
    public IdempotencyStatus Status { get; private set; }

    /// <summary>
    /// Gets the associated resource identifier.
    /// </summary>
    public string? ResourceId { get; private set; }

    /// <summary>Gets the cart ETag captured for this checkout, when applicable.</summary>
    public string? CartETag { get; private set; }

    /// <summary>
    /// Gets the creation timestamp in UTC.
    /// </summary>
    public DateTime CreatedAtUtc { get; }

    /// <summary>
    /// Gets the expiry timestamp in UTC.
    /// </summary>
    public DateTime ExpiresAtUtc { get; private set; }

    /// <summary>
    /// Initializes a processing idempotency record.
    /// </summary>
    public IdempotencyRecord(
        string customerId,
        string idempotencyKey,
        string requestFingerprint,
        TimeSpan retention,
        IdempotencyOperation operation = IdempotencyOperation.Checkout)
        : this(
            Guid.NewGuid().ToString(),
            customerId,
            idempotencyKey,
            requestFingerprint,
            IdempotencyStatus.Processing,
            null,
            DateTime.UtcNow,
            DateTime.UtcNow.Add(retention),
            operation,
            null,
            null)
    {
    }

    private IdempotencyRecord(
        string id,
        string customerId,
        string idempotencyKey,
        string requestFingerprint,
        IdempotencyStatus status,
        string? resourceId,
        DateTime createdAtUtc,
        DateTime expiresAtUtc,
        IdempotencyOperation operation,
        string? etag,
        string? cartETag)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        if (idempotencyKey.Length > 128)
            throw new ArgumentOutOfRangeException(nameof(idempotencyKey), "Idempotency keys cannot exceed 128 characters.");
        ArgumentException.ThrowIfNullOrWhiteSpace(requestFingerprint);
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        if (!Enum.IsDefined(operation)) throw new ArgumentOutOfRangeException(nameof(operation));
        if (expiresAtUtc <= createdAtUtc) throw new ArgumentException("Expiry must be later than creation.");

        Id = id.Trim();
        CustomerId = customerId.Trim();
        IdempotencyKey = idempotencyKey.Trim();
        RequestFingerprint = requestFingerprint.Trim();
        Status = status;
        ResourceId = string.IsNullOrWhiteSpace(resourceId) ? null : resourceId.Trim();
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        Operation = operation;
        ETag = etag;
        CartETag = cartETag;
    }

    /// <summary>
    /// Restores a persisted idempotency record.
    /// </summary>
    public static IdempotencyRecord Restore(
        string id,
        string customerId,
        string idempotencyKey,
        string requestFingerprint,
        IdempotencyStatus status,
        string? resourceId,
        DateTime createdAtUtc,
        DateTime expiresAtUtc,
        IdempotencyOperation operation = IdempotencyOperation.Checkout,
        string? etag = null,
        string? cartETag = null)
    {
        return new IdempotencyRecord(
            id,
            customerId,
            idempotencyKey,
            requestFingerprint,
            status,
            resourceId,
            createdAtUtc,
            expiresAtUtc,
            operation,
            etag,
            cartETag);
    }

    /// <summary>Updates the Cosmos persistence ETag after a successful write.</summary>
    public void SetETag(string? etag) => ETag = etag;

    /// <summary>Captures the cart version associated with a checkout attempt.</summary>
    public void SetCartETag(string? cartETag) => CartETag = string.IsNullOrWhiteSpace(cartETag) ? null : cartETag.Trim();

    /// <summary>Associates a processing operation with its generated resource before external work begins.</summary>
    public void Begin(string resourceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceId);
        if (Status != IdempotencyStatus.Processing)
            throw new InvalidOperationException("Only processing records can be associated with a resource.");
        ResourceId = resourceId.Trim();
    }

    /// <summary>
    /// Marks the operation as completed and associates it with a resource.
    /// </summary>
    public void Complete(string resourceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceId);
        if (Status != IdempotencyStatus.Processing) throw new InvalidOperationException("Only processing records can be completed.");
        Status = IdempotencyStatus.Completed;
        ExpiresAtUtc = DateTime.UtcNow.Add(ExpiresAtUtc - CreatedAtUtc);
        ResourceId = resourceId.Trim();
    }

    /// <summary>
    /// Marks the operation as failed so it can be reconciled or retried.
    /// </summary>
    public void Fail()
    {
        Fail(null);
    }

    /// <summary>Marks the operation as failed and associates it with an optional resource.</summary>
    public void Fail(string? resourceId)
    {
        if (Status != IdempotencyStatus.Processing) throw new InvalidOperationException("Only processing records can fail.");
        Status = IdempotencyStatus.Failed;
        ExpiresAtUtc = DateTime.UtcNow.Add(ExpiresAtUtc - CreatedAtUtc);
        ResourceId = string.IsNullOrWhiteSpace(resourceId) ? ResourceId : resourceId.Trim();
    }

    /// <summary>Moves a failed record back to processing for a durable retry.</summary>
    public void Retry()
    {
        if (Status != IdempotencyStatus.Failed)
            throw new InvalidOperationException("Only failed records can be retried.");

        Status = IdempotencyStatus.Processing;
    }
}
