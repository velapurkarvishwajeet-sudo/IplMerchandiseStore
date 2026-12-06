namespace IplMerchandise.Domain.Enums;

/// <summary>Identifies the operation protected by an idempotency record.</summary>
public enum IdempotencyOperation
{
    /// <summary>A checkout workflow.</summary>
    Checkout = 1,

    /// <summary>A cart mutation.</summary>
    CartMutation = 2
}
