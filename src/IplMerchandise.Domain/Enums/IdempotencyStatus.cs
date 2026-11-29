namespace IplMerchandise.Domain.Enums;

/// <summary>
/// Defines the lifecycle status of an idempotency record.
/// </summary>
public enum IdempotencyStatus
{
    /// <summary>The operation is currently in progress.</summary>
    Processing = 1,

    /// <summary>The operation completed successfully.</summary>
    Completed = 2,

    /// <summary>The operation failed and requires reconciliation or retry.</summary>
    Failed = 3
}
