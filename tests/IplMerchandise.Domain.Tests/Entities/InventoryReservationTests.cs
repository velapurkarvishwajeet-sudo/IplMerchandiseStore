
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;
using Xunit;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class InventoryReservationTests
{
    [Fact]
    public void Constructor_Should_Create_Reserved_Reservation()
    {
        var reservation = CreateReservation();

        Assert.Equal(InventoryReservationStatus.Reserved, reservation.Status);
        Assert.Equal(5, reservation.Quantity);
        Assert.Equal("ORDER-001", reservation.OrderId);
    }

    [Fact]
    public void Commit_Should_Change_Status_To_Committed()
    {
        var reservation = CreateReservation();

        reservation.Commit();

        Assert.Equal(InventoryReservationStatus.Committed, reservation.Status);
    }

    [Fact]
    public void Release_Should_Change_Status_To_Released()
    {
        var reservation = CreateReservation();

        reservation.Release();

        Assert.Equal(InventoryReservationStatus.Released, reservation.Status);
    }

    [Fact]
    public void Expire_Should_Change_Status_To_Expired_When_Expiry_Has_Passed()
    {
        var reservation = CreateReservation(
            DateTime.UtcNow.AddMinutes(-5));

        reservation.Expire();

        Assert.Equal(InventoryReservationStatus.Expired, reservation.Status);
    }

    [Fact]
    public void Expire_Should_Throw_When_Reservation_Has_Not_Expired()
    {
        var reservation = CreateReservation(
            DateTime.UtcNow.AddMinutes(10));

        Assert.Throws<InvalidOperationException>(
            () => reservation.Expire());
    }

    [Fact]
    public void Commit_Should_Throw_When_Reservation_Is_Already_Released()
    {
        var reservation = CreateReservation();

        reservation.Release();

        Assert.Throws<InvalidOperationException>(
            () => reservation.Commit());
    }

    [Fact]
    public void Release_Should_Throw_When_Reservation_Is_Already_Committed()
    {
        var reservation = CreateReservation();

        reservation.Commit();

        Assert.Throws<InvalidOperationException>(
            () => reservation.Release());
    }

    [Fact]
    public void Constructor_Should_Reject_NonPositive_Quantity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateReservation(quantity: 0));
    }

    [Fact]
    public void Constructor_Should_Reject_NonUtc_ExpiryTimestamp()
    {
        var localExpiry = DateTime.SpecifyKind(
            DateTime.Now,
            DateTimeKind.Local);

        Assert.Throws<ArgumentException>(
            () => CreateReservation(localExpiry));
    }

    private static InventoryReservation CreateReservation(
        DateTime? expiresAtUtc = null,
        int quantity = 5)
    {
        return new InventoryReservation(
            Guid.NewGuid().ToString(),
            "MI",
            "ORDER-001",
            "VARIANT-001",
            quantity,
            expiresAtUtc);
    }
}
