using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Application.Features.Cart.Commands;

internal static class CartMutationIdempotency
{
    public static async Task<IdempotencyRecord?> GetExistingAsync(
        IIdempotencyRepository repository,
        string customerId,
        string? requestId,
        string fingerprint,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(requestId))
            return null;

        var record = await repository.GetAsync(customerId, requestId, cancellationToken);
        if (record is null)
            return null;

        ValidateRequest(record, fingerprint);
        if (record.Status == IdempotencyStatus.Processing)
            throw new InvalidOperationException("A cart mutation with this idempotency key is already in progress.");
        return record;
    }

    public static async Task<(IdempotencyRecord? Record, bool AlreadyCompleted)> BeginAsync(
        IIdempotencyRepository repository,
        string customerId,
        string? requestId,
        string fingerprint,
        IdempotencyRecord? existingRecord,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(requestId))
            return (null, false);

        if (existingRecord is not null)
        {
            existingRecord.Retry();
            await repository.SaveAsync(existingRecord, cancellationToken);
            return (existingRecord, false);
        }

        var newRecord = new IdempotencyRecord(
            customerId,
            requestId,
            fingerprint,
            TimeSpan.FromDays(7),
            IdempotencyOperation.CartMutation);
        if (await repository.CreateAsync(newRecord, cancellationToken))
            return (newRecord, false);

        var concurrentRecord = await repository.GetAsync(customerId, requestId, cancellationToken)
            ?? throw new InvalidOperationException("The cart mutation idempotency record could not be loaded.");

        ValidateRequest(concurrentRecord, fingerprint);

        if (concurrentRecord.Status == IdempotencyStatus.Completed)
            return (concurrentRecord, true);

        throw new InvalidOperationException("A cart mutation with this idempotency key is already in progress.");
    }

    public static async Task CompleteAsync(
        IIdempotencyRepository repository,
        IdempotencyRecord? record,
        string cartId,
        CancellationToken cancellationToken)
    {
        if (record is null)
            return;

        record.Complete(cartId);
        await repository.SaveAsync(record, cancellationToken);
    }

    public static async Task FailAsync(
        IIdempotencyRepository repository,
        IdempotencyRecord? record,
        CancellationToken cancellationToken)
    {
        if (record is null)
            return;

        record.Fail();
        await repository.SaveAsync(record, cancellationToken);
    }

    private static void ValidateRequest(IdempotencyRecord record, string fingerprint)
    {
        if (record.Operation != IdempotencyOperation.CartMutation ||
            !string.Equals(record.RequestFingerprint, fingerprint, StringComparison.Ordinal))
            throw new InvalidOperationException("The idempotency key was already used with a different request.");
    }
}

