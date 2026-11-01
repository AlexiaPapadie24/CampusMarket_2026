using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using FluentAssertions;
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
    public void Given_Reservation_When_Executing_Then_IsActiveAndExpiresAfter48Hours()
    {
        var reservation = NewReservation();

        (reservation.Status).Should().Be(ReservationStatus.Active);
        (reservation.CreatedAt).Should().Be(Now);
        (reservation.ExpiresAt).Should().Be(Now.AddHours(Reservation.LifetimeHours));
        (Reservation.LifetimeHours).Should().Be(48);
    }

    // ---------- R6 ----------

    [Fact]
    public void Given_Reservation_When_CheckingActivity_Then_TrueUntilExpiry()
    {
        var reservation = NewReservation();

        (reservation.IsActive(Now)).Should().BeTrue();
        (reservation.IsActive(Now.AddHours(47).AddMinutes(59))).Should().BeTrue();
    }

    [Fact]
    public void Given_Reservation_When_CheckingActivity_Then_FalseExactlyAtAndAfterExpiry()
    {
        var reservation = NewReservation();

        (reservation.IsActive(Now.AddHours(48))).Should().BeFalse();
        (reservation.IsActive(Now.AddHours(49))).Should().BeFalse();
    }

    [Theory]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Completed)]
    [InlineData(ReservationStatus.Expired)]
    public void Given_Reservation_When_CheckingActivity_Then_FalseOnceStatusIsNotActiveEvenBeforeExpiry(ReservationStatus target)
    {
        var reservation = NewReservation();
        Apply(reservation, target);

        (reservation.IsActive(Now.AddHours(1))).Should().BeFalse();
    }

    // ---------- Transitions ----------

    [Fact]
    public void Given_Reservation_When_Executing_Then_BeforeExpiryFailsWithNotExpiredAndKeepsActive()
    {
        var reservation = NewReservation();

        var result = reservation.Expire(Now.AddHours(Reservation.LifetimeHours - 1));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotExpired");
        (reservation.Status).Should().Be(ReservationStatus.Active);
    }

    [Theory]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Completed)]
    [InlineData(ReservationStatus.Expired)]
    public void Given_Reservation_When_TransitioningReservation_Then_CanMoveToEachFinalStatus(ReservationStatus target)
    {
        var reservation = NewReservation();

        var result = Apply(reservation, target);

        (result.IsSuccess).Should().BeTrue();
        (reservation.Status).Should().Be(target);
    }

    [Theory]
    [InlineData(ReservationStatus.Cancelled, ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Cancelled, ReservationStatus.Completed)]
    [InlineData(ReservationStatus.Cancelled, ReservationStatus.Expired)]
    [InlineData(ReservationStatus.Completed, ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Completed, ReservationStatus.Expired)]
    [InlineData(ReservationStatus.Expired, ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Expired, ReservationStatus.Completed)]
    public void Given_Reservation_When_TransitioningReservation_Then_CannotChangeAgain(ReservationStatus first, ReservationStatus second)
    {
        var reservation = NewReservation();
        Apply(reservation, first);

        var result = Apply(reservation, second);

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotActive");
        (reservation.Status).Should().Be(first);
    }
}
