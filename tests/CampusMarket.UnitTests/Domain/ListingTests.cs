using System.Collections.Concurrent;
using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.ValueObjects;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Domain;

public class ListingTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static Money M(decimal amount) => Money.Create(amount).Value;

    private static Result<Listing> Create(
        Guid? sellerId = null,
        string? title = "Calculus book",
        Category category = Category.Textbooks,
        Condition condition = Condition.Good,
        decimal asking = 100m,
        decimal original = 200m,
        int age = 12)
        => Listing.CreateDraft(sellerId ?? Guid.NewGuid(), title, category, condition, M(asking), M(original), age);

    // ---------- Creation and validation ----------

    [Fact]
    public void Given_Listing_When_CreatingDraft_Then_ValidStartsAsDraftWithVersionOne()
    {
        var seller = Guid.NewGuid();

        var result = Create(seller, "  Calculus book  ");

        (result.IsSuccess).Should().BeTrue();
        var listing = result.Value;
        (listing.Id).Should().NotBe(Guid.Empty);
        (listing.SellerId).Should().Be(seller);
        (listing.Title).Should().Be("Calculus book");
        (listing.Status).Should().Be(ListingStatus.Draft);
        (listing.Version).Should().Be(1);
        (listing.SoldPrice).Should().BeNull();
        (listing.Reservations).Should().BeEmpty();
    }

    [Fact]
    public void Given_Listing_When_CreatingDraft_Then_RejectsEmptySeller()
        => ResultAssert.Failed(Create(sellerId: Guid.Empty), ErrorType.Validation, "Listing.SellerRequired");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ab")]
    public void Given_Listing_When_CreatingDraft_Then_RejectsInvalidTitle(string? title)
        => ResultAssert.Failed(Create(title: title), ErrorType.Validation, "Listing.TitleInvalid");

    [Fact]
    public void Given_Listing_When_CreatingDraft_Then_RejectsTooLongTitle()
        => ResultAssert.Failed(
            Create(title: new string('a', Listing.MaxTitleLength + 1)),
            ErrorType.Validation, "Listing.TitleInvalid");

    [Theory]
    [InlineData(3)]
    [InlineData(100)]
    public void Given_Listing_When_CreatingDraft_Then_AcceptsTitleLengthBoundaries(int length)
        => (Create(title: new string('a', length)).IsSuccess).Should().BeTrue();

    [Fact]
    public void Given_Listing_When_CreatingDraft_Then_RejectsZeroAskingPrice()
        => ResultAssert.Failed(Create(asking: 0m), ErrorType.Validation, "Listing.AskingPriceInvalid");

    [Fact]
    public void Given_Listing_When_CreatingDraft_Then_RejectsZeroOriginalPrice()
        => ResultAssert.Failed(Create(original: 0m), ErrorType.Validation, "Listing.OriginalPriceInvalid");

    [Theory]
    [InlineData(-1)]
    [InlineData(601)]
    public void Given_Listing_When_CreatingDraft_Then_RejectsAgeOutOfRange(int age)
        => ResultAssert.Failed(Create(age: age), ErrorType.Validation, "Listing.AgeInvalid");

    [Theory]
    [InlineData(0)]
    [InlineData(600)]
    public void Given_Listing_When_CreatingDraft_Then_AcceptsAgeBoundaries(int age)
        => (Create(age: age).IsSuccess).Should().BeTrue();

    [Fact]
    public void Given_Listing_When_CreatingDraft_Then_RejectsUndefinedCategory()
        => ResultAssert.Failed(Create(category: (Category)99), ErrorType.Validation, "Listing.CategoryInvalid");

    [Fact]
    public void Given_Listing_When_CreatingDraft_Then_RejectsUndefinedCondition()
        => ResultAssert.Failed(Create(condition: (Condition)99), ErrorType.Validation, "Listing.ConditionInvalid");

    // ---------- R1: Publish ----------

    [Fact]
    public void Given_Listing_When_Publishing_Then_DraftBecomesActiveAndIncrementsVersion()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        var before = listing.Version;

        var result = listing.Publish();

        (result.IsSuccess).Should().BeTrue();
        (listing.Status).Should().Be(ListingStatus.Active);
        (listing.Version).Should().Be(before + 1);
    }

    [Theory]
    [InlineData(ListingStatus.Active)]
    [InlineData(ListingStatus.Reserved)]
    [InlineData(ListingStatus.Sold)]
    public void Given_Listing_When_Publishing_Then_NonDraftFailsWithNotDraftAndKeepsState(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        var version = listing.Version;

        var result = listing.Publish();

        ResultAssert.Failed(result, ErrorType.Validation, "Listing.NotDraft");
        (listing.Status).Should().Be(status);
        (listing.Version).Should().Be(version);
    }

    // ---------- Unpublish (take down) ----------

    [Fact]
    public void Given_ActiveListing_When_Unpublishing_Then_BecomesDraftAndIncrementsVersion()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);
        var before = listing.Version;

        var result = listing.Unpublish();

        (result.IsSuccess).Should().BeTrue();
        (listing.Status).Should().Be(ListingStatus.Draft);
        (listing.Version).Should().Be(before + 1);
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Reserved)]
    [InlineData(ListingStatus.Sold)]
    public void Given_Listing_When_Unpublishing_Then_NonActiveFailsWithNotActiveAndKeepsState(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        var version = listing.Version;

        var result = listing.Unpublish();

        ResultAssert.Failed(result, ErrorType.Validation, "Listing.NotActive");
        (listing.Status).Should().Be(status);
        (listing.Version).Should().Be(version);
    }

    [Fact]
    public void Given_UnpublishedListing_When_PublishingAgain_Then_BecomesActive()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);
        listing.Unpublish();

        var result = listing.Publish();

        (result.IsSuccess).Should().BeTrue();
        (listing.Status).Should().Be(ListingStatus.Active);
    }

    // ---------- R2, R3, R4: Reserve ----------

    [Fact]
    public void Given_Listing_When_Reserving_Then_ActiveCreatesReservationHoldingTheListing()
    {
        var seller = Guid.NewGuid();
        var buyer = Guid.NewGuid();
        var listing = TestData.InStatus(seller, ListingStatus.Active);
        var before = listing.Version;

        var result = listing.Reserve(buyer, Now);

        (result.IsSuccess).Should().BeTrue();
        var reservation = result.Value;
        (listing.Status).Should().Be(ListingStatus.Reserved);
        (listing.Version).Should().Be(before + 1);
        (reservation.ListingId).Should().Be(listing.Id);
        (reservation.BuyerId).Should().Be(buyer);
        (reservation.Status).Should().Be(ReservationStatus.Active);
        (reservation.CreatedAt).Should().Be(Now);
        (reservation.ExpiresAt).Should().Be(Now.AddHours(48));
        ((listing.Reservations).Should().ContainSingle().Which).Should().BeSameAs(reservation);
        (listing.CurrentReservation).Should().BeSameAs(reservation);
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Reserved)]
    public void Given_Listing_When_Reserving_Then_NotActiveFailsWithNotAvailable(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        var reservationsBefore = listing.Reservations.Count;
        var version = listing.Version;

        var result = listing.Reserve(Guid.NewGuid(), Now);

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.NotAvailable");
        (listing.Status).Should().Be(status);
        (listing.Version).Should().Be(version);
        (listing.Reservations.Count).Should().Be(reservationsBefore);
    }

    [Fact]
    public void Given_Listing_When_Reserving_Then_SoldFailsWithSold()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Sold);

        var result = listing.Reserve(Guid.NewGuid(), Now);

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.Sold");
        (listing.Status).Should().Be(ListingStatus.Sold);
    }

    [Fact]
    public void Given_Listing_When_Reserving_Then_OwnListingFailsWithOwnListingAndKeepsState()
    {
        var seller = Guid.NewGuid();
        var listing = TestData.InStatus(seller, ListingStatus.Active);
        var version = listing.Version;

        var result = listing.Reserve(seller, Now);

        ResultAssert.Failed(result, ErrorType.Validation, "Reservation.OwnListing");
        (listing.Status).Should().Be(ListingStatus.Active);
        (listing.Version).Should().Be(version);
        (listing.Reservations).Should().BeEmpty();
    }

    [Fact]
    public void Given_Listing_When_Reserving_Then_ConcurrentAttemptsExactlyOneWins()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);
        var results = new ConcurrentBag<Result<Reservation>>();

        Parallel.For(0, 20, _ => results.Add(listing.Reserve(Guid.NewGuid(), Now)));

        (results).Should().ContainSingle(result => result.IsSuccess);
        (listing.Status).Should().Be(ListingStatus.Reserved);
        (listing.Reservations).Should().ContainSingle();
    }

    [Fact]
    public void Given_Listing_When_Executing_Then_CannotBeModifiedFromOutside()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);
        var reservation = listing.Reserve(Guid.NewGuid(), Now).Value;

        (listing.Reservations is List<Reservation>).Should().BeFalse();
        ((Action)(() => ((IList<Reservation>)listing.Reservations).Add(reservation))).Should().Throw<NotSupportedException>();
    }

    // ---------- CancelReservation / ExpireReservation ----------

    [Fact]
    public void Given_Listing_When_CancellingReservation_Then_ReservedReturnsToActiveAndCancelsReservation()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);
        var reservation = listing.CurrentReservation!;
        var before = listing.Version;

        var result = listing.CancelReservation(reservation);

        (result.IsSuccess).Should().BeTrue();
        (listing.Status).Should().Be(ListingStatus.Active);
        (reservation.Status).Should().Be(ReservationStatus.Cancelled);
        (listing.Version).Should().Be(before + 1);
    }

    [Fact]
    public void Given_Listing_When_ExpiringReservation_Then_ReservedReturnsToActiveAndExpiresReservation()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);
        var reservation = listing.CurrentReservation!;
        var before = listing.Version;

        var result = listing.ExpireReservation(reservation, Now.AddHours(Reservation.LifetimeHours));

        (result.IsSuccess).Should().BeTrue();
        (listing.Status).Should().Be(ListingStatus.Active);
        (reservation.Status).Should().Be(ReservationStatus.Expired);
        (listing.Version).Should().Be(before + 1);
    }

    [Fact]
    public void Given_Listing_When_ExpiringReservation_Then_BeforeExpiryFailsWithNotExpiredAndKeepsReserved()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);
        var reservation = listing.CurrentReservation!;

        var result = listing.ExpireReservation(reservation, Now.AddHours(Reservation.LifetimeHours - 1));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotExpired");
        (listing.Status).Should().Be(ListingStatus.Reserved);
        (reservation.Status).Should().Be(ReservationStatus.Active);
    }

    [Fact]
    public void Given_Listing_When_ExpiringReservation_Then_ReservationFromAnotherListingFailsWithNotActive()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);
        var other = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved).CurrentReservation!;

        var result = listing.ExpireReservation(other, Now.AddHours(Reservation.LifetimeHours));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotActive");
        (listing.Status).Should().Be(ListingStatus.Reserved);
    }

    [Fact]
    public void Given_Listing_When_CancellingReservation_Then_ReservationFromAnotherListingFailsWithNotActive()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);
        var other = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved).CurrentReservation!;

        var result = listing.CancelReservation(other);

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotActive");
        (listing.Status).Should().Be(ListingStatus.Reserved);
    }

    [Fact]
    public void Given_Listing_When_CancellingReservation_Then_AlreadyCancelledReservationFailsWithNotActive()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);
        var stale = listing.CurrentReservation!;
        listing.CancelReservation(stale);
        listing.Reserve(Guid.NewGuid(), Now);

        var result = listing.CancelReservation(stale);

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotActive");
        (listing.Status).Should().Be(ListingStatus.Reserved);
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Active)]
    [InlineData(ListingStatus.Sold)]
    public void Given_Listing_When_CancellingReservation_Then_NotReservedFailsWithNotReserved(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        var reservation = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved).CurrentReservation!;

        ResultAssert.Failed(listing.CancelReservation(reservation), ErrorType.Conflict, "Listing.NotReserved");
        (listing.Status).Should().Be(status);
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Active)]
    [InlineData(ListingStatus.Sold)]
    public void Given_Listing_When_ExpiringReservation_Then_NotReservedFailsWithNotReserved(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        var reservation = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved).CurrentReservation!;

        ResultAssert.Failed(
            listing.ExpireReservation(reservation, Now.AddHours(Reservation.LifetimeHours)),
            ErrorType.Conflict, "Listing.NotReserved");
        (listing.Status).Should().Be(status);
    }

    // ---------- MarkSold ----------

    [Fact]
    public void Given_Listing_When_MarkingSold_Then_ReservedBecomesSoldRecordsPriceAndCompletesReservation()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);
        var reservation = listing.CurrentReservation!;
        var before = listing.Version;

        var result = listing.MarkSold(reservation, M(90m));

        (result.IsSuccess).Should().BeTrue();
        (listing.Status).Should().Be(ListingStatus.Sold);
        (listing.SoldPrice!.Amount).Should().Be(90m);
        (reservation.Status).Should().Be(ReservationStatus.Completed);
        (listing.Version).Should().Be(before + 1);
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Active)]
    [InlineData(ListingStatus.Sold)]
    public void Given_Listing_When_MarkingSold_Then_NotReservedFailsWithNotReserved(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        var reservation = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved).CurrentReservation!;
        var soldPriceBefore = listing.SoldPrice;

        ResultAssert.Failed(listing.MarkSold(reservation, M(90m)), ErrorType.Conflict, "Listing.NotReserved");
        (listing.Status).Should().Be(status);
        (listing.SoldPrice).Should().Be(soldPriceBefore);
    }

    [Fact]
    public void Given_Listing_When_MarkingSold_Then_ReservationFromAnotherListingFailsWithNotActive()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);
        var other = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved).CurrentReservation!;

        var result = listing.MarkSold(other, M(90m));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotActive");
        (listing.Status).Should().Be(ListingStatus.Reserved);
    }

    [Fact]
    public void Given_Listing_When_MarkingSold_Then_AlreadyCancelledReservationFailsWithNotActive()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);
        var stale = listing.CurrentReservation!;
        listing.CancelReservation(stale);
        listing.Reserve(Guid.NewGuid(), Now);

        var result = listing.MarkSold(stale, M(90m));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotActive");
        (listing.Status).Should().Be(ListingStatus.Reserved);
    }

    [Fact]
    public void Given_Listing_When_MarkingSold_Then_RejectsZeroPriceAndKeepsReserved()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);
        var reservation = listing.CurrentReservation!;

        ResultAssert.Failed(listing.MarkSold(reservation, Money.Zero), ErrorType.Validation, "Listing.SoldPriceInvalid");
        (listing.Status).Should().Be(ListingStatus.Reserved);
        (reservation.Status).Should().Be(ReservationStatus.Active);
        (listing.SoldPrice).Should().BeNull();
    }

    // ---------- Update / editable ----------

    [Theory]
    [InlineData(ListingStatus.Draft, true)]
    [InlineData(ListingStatus.Active, true)]
    [InlineData(ListingStatus.Reserved, false)]
    [InlineData(ListingStatus.Sold, false)]
    public void Given_Listing_When_Executing_Then_DependsOnStatus(ListingStatus status, bool expected)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);

        (listing.IsEditable).Should().Be(expected);
        (listing.EnsureEditable().IsSuccess).Should().Be(expected);
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Active)]
    public void Given_Listing_When_Updating_Then_EditableListingChangesFieldsAndIncrementsVersion(ListingStatus status)
    {
        var seller = Guid.NewGuid();
        var listing = TestData.InStatus(seller, status);
        var before = listing.Version;

        var result = listing.Update("  New title ", Category.Laptops, Condition.Worn, M(80m), M(250m), 24);

        (result.IsSuccess).Should().BeTrue();
        (listing.Title).Should().Be("New title");
        (listing.Category).Should().Be(Category.Laptops);
        (listing.Condition).Should().Be(Condition.Worn);
        (listing.AskingPrice.Amount).Should().Be(80m);
        (listing.OriginalPrice.Amount).Should().Be(250m);
        (listing.AgeInMonths).Should().Be(24);
        (listing.Version).Should().Be(before + 1);

        // Seller, status and sold price can never change through Update.
        (listing.SellerId).Should().Be(seller);
        (listing.Status).Should().Be(status);
        (listing.SoldPrice).Should().BeNull();
    }

    [Theory]
    [InlineData(ListingStatus.Reserved)]
    [InlineData(ListingStatus.Sold)]
    public void Given_Listing_When_Updating_Then_ReservedOrSoldFailsWithNotEditableAndKeepsFields(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        var title = listing.Title;
        var version = listing.Version;

        var result = listing.Update("New title", Category.Laptops, Condition.Worn, M(80m), M(250m), 24);

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.NotEditable");
        (listing.Title).Should().Be(title);
        (listing.Version).Should().Be(version);
    }

    [Fact]
    public void Given_Listing_When_Updating_Then_InvalidDataFailsAndKeepsState()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        var version = listing.Version;

        var result = listing.Update("", Category.Laptops, Condition.Worn, M(80m), M(250m), 24);

        ResultAssert.Failed(result, ErrorType.Validation, "Listing.TitleInvalid");
        (listing.Title).Should().Be("Calculus book");
        (listing.Version).Should().Be(version);
    }

    [Fact]
    public void Given_Listing_When_Updating_Then_RejectsZeroOriginalPriceAndKeepsState()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        var version = listing.Version;

        var result = listing.Update("New title", Category.Laptops, Condition.Worn, M(80m), Money.Zero, 24);

        ResultAssert.Failed(result, ErrorType.Validation, "Listing.OriginalPriceInvalid");
        (listing.Title).Should().Be("Calculus book");
        (listing.Version).Should().Be(version);
    }

    // ---------- Version (R8 token) ----------

    [Fact]
    public void Given_Listing_When_ChangingState_Then_IncrementsOnEveryStateChange()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        (listing.Version).Should().Be(1);

        listing.Publish();
        (listing.Version).Should().Be(2);

        var reservation = listing.Reserve(Guid.NewGuid(), Now).Value;
        (listing.Version).Should().Be(3);

        listing.MarkSold(reservation, M(90m));
        (listing.Version).Should().Be(4);
    }
}
