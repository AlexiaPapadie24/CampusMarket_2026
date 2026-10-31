using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using Xunit;

namespace CampusMarket.UnitTests.Domain;

public class ReservationTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset AfterExpiry = Now.AddHours(Reservation.LifetimeHours);

    // Reservation.Create is internal: reservations come from Listing.Reserve.
    private static Reservation NewReservation()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);
        return listing.Reserve(Guid.NewGuid(), Now).Value;
    }

    private static Result Apply(Reservation reservation, ReservationStatus target) => target switch
    {
        ReservationStatus.Cancelled => reservation.Cancel(),
        ReservationStatus.Completed => reservation.Complete(),
        ReservationStatus.Expired => reservation.Expire(AfterExpiry),
        _ => throw new ArgumentOutOfRangeException(nameof(target), target, null)
    };

    [Fact]
    public void NewReservation_IsActive_AndExpiresAfter48Hours()
    {
        var reservation = NewReservation();

        Assert.Equal(ReservationStatus.Active, reservation.Status);
        Assert.Equal(Now, reservation.CreatedAt);
        Assert.Equal(Now.AddHours(Reservation.LifetimeHours), reservation.ExpiresAt);
        Assert.Equal(48, Reservation.LifetimeHours);
    }

    // ---------- R6 ----------

    [Fact]
    public void IsActive_TrueUntilExpiry()
    {
        var reservation = NewReservation();

        Assert.True(reservation.IsActive(Now));
        Assert.True(reservation.IsActive(Now.AddHours(47).AddMinutes(59)));
    }

    [Fact]
    public void IsActive_FalseExactlyAtAndAfterExpiry()
    {
        var reservation = NewReservation();

        Assert.False(reservation.IsActive(Now.AddHours(48)));
        Assert.False(reservation.IsActive(Now.AddHours(49)));
    }

    [Theory]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Completed)]
    [InlineData(ReservationStatus.Expired)]
    public void IsActive_FalseOnceStatusIsNotActive_EvenBeforeExpiry(ReservationStatus target)
    {
        var reservation = NewReservation();
        Apply(reservation, target);

        Assert.False(reservation.IsActive(Now.AddHours(1)));
    }

    // ---------- Transitions ----------

    [Fact]
    public void Expire_BeforeExpiry_FailsWithNotExpired_AndKeepsActive()
    {
        var reservation = NewReservation();

        var result = reservation.Expire(Now.AddHours(Reservation.LifetimeHours - 1));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotExpired");
        Assert.Equal(ReservationStatus.Active, reservation.Status);
    }

    [Theory]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Completed)]
    [InlineData(ReservationStatus.Expired)]
    public void ActiveReservation_CanMoveToEachFinalStatus(ReservationStatus target)
    {
        var reservation = NewReservation();

        var result = Apply(reservation, target);

        Assert.True(result.IsSuccess);
        Assert.Equal(target, reservation.Status);
    }

    [Theory]
    [InlineData(ReservationStatus.Cancelled, ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Cancelled, ReservationStatus.Completed)]
    [InlineData(ReservationStatus.Cancelled, ReservationStatus.Expired)]
    [InlineData(ReservationStatus.Completed, ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Completed, ReservationStatus.Expired)]
    [InlineData(ReservationStatus.Expired, ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Expired, ReservationStatus.Completed)]
    public void NonActiveReservation_CannotChangeAgain(ReservationStatus first, ReservationStatus second)
    {
        var reservation = NewReservation();
        Apply(reservation, first);

        var result = Apply(reservation, second);

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotActive");
        Assert.Equal(first, reservation.Status);
    }
}
