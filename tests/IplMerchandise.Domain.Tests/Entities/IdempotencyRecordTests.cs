using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class IdempotencyRecordTests
{
    [Fact]
    public void Constructor_Should_CreateProcessingRecord()
    {
        var record = new IdempotencyRecord("CUSTOMER-1", "KEY-1", "FINGERPRINT", TimeSpan.FromHours(1));

        Assert.Equal("CUSTOMER-1", record.CustomerId);
        Assert.Equal("KEY-1", record.IdempotencyKey);
        Assert.Equal("FINGERPRINT", record.RequestFingerprint);
        Assert.Equal(IdempotencyStatus.Processing, record.Status);
    }

    [Fact]
    public void Complete_Should_AssociateOrderResource()
    {
        var record = new IdempotencyRecord("CUSTOMER-1", "KEY-1", "FINGERPRINT", TimeSpan.FromHours(1));

        record.Complete("ORDER-1");

        Assert.Equal(IdempotencyStatus.Completed, record.Status);
        Assert.Equal("ORDER-1", record.ResourceId);
    }

    [Fact]
    public void Fail_Should_MoveRecordToFailed()
    {
        var record = new IdempotencyRecord("CUSTOMER-1", "KEY-1", "FINGERPRINT", TimeSpan.FromHours(1));

        record.Fail("ORDER-1");

        Assert.Equal(IdempotencyStatus.Failed, record.Status);
        Assert.Equal("ORDER-1", record.ResourceId);
    }

    [Fact]
    public void Retry_Should_ChangeFailedRecordToProcessing()
    {
        var record = new IdempotencyRecord("CUSTOMER-1", "KEY-1", "FINGERPRINT", TimeSpan.FromHours(1));
        record.Fail();

        record.Retry();

        Assert.Equal(IdempotencyStatus.Processing, record.Status);
    }
}
