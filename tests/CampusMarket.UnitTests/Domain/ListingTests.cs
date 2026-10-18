using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.ValueObjects;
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
    public void CreateDraft_Valid_StartsAsDraftWithVersionOne()
    {
        var seller = Guid.NewGuid();

        var result = Create(seller, "  Calculus book  ");

        Assert.True(result.IsSuccess);
        var listing = result.Value;
        Assert.NotEqual(Guid.Empty, listing.Id);
        Assert.Equal(seller, listing.SellerId);
        Assert.Equal("Calculus book", listing.Title);
        Assert.Equal(ListingStatus.Draft, listing.Status);
        Assert.Equal(1, listing.Version);
        Assert.Null(listing.SoldPrice);
        Assert.Empty(listing.Reservations);
    }

    [Fact]
    public void CreateDraft_RejectsEmptySeller()
        => ResultAssert.Failed(Create(sellerId: Guid.Empty), ErrorType.Validation, "Listing.SellerRequired");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ab")]
    public void CreateDraft_RejectsInvalidTitle(string? title)
        => ResultAssert.Failed(Create(title: title), ErrorType.Validation, "Listing.TitleInvalid");

    [Fact]
    public void CreateDraft_RejectsTooLongTitle()
        => ResultAssert.Failed(
            Create(title: new string('a', Listing.MaxTitleLength + 1)),
            ErrorType.Validation, "Listing.TitleInvalid");

    [Theory]
    [InlineData(3)]
    [InlineData(100)]
    public void CreateDraft_AcceptsTitleLengthBoundaries(int length)
        => Assert.True(Create(title: new string('a', length)).IsSuccess);

    [Fact]
    public void CreateDraft_RejectsZeroAskingPrice()
        => ResultAssert.Failed(Create(asking: 0m), ErrorType.Validation, "Listing.AskingPriceInvalid");

    [Theory]
    [InlineData(-1)]
    [InlineData(601)]
    public void CreateDraft_RejectsAgeOutOfRange(int age)
        => ResultAssert.Failed(Create(age: age), ErrorType.Validation, "Listing.AgeInvalid");

    [Theory]
    [InlineData(0)]
    [InlineData(600)]
    public void CreateDraft_AcceptsAgeBoundaries(int age)
        => Assert.True(Create(age: age).IsSuccess);

    [Fact]
    public void CreateDraft_RejectsUndefinedCategory()
        => ResultAssert.Failed(Create(category: (Category)99), ErrorType.Validation, "Listing.CategoryInvalid");

    [Fact]
    public void CreateDraft_RejectsUndefinedCondition()
        => ResultAssert.Failed(Create(condition: (Condition)99), ErrorType.Validation, "Listing.ConditionInvalid");

    // ---------- R1: Publish ----------

    [Fact]
    public void Publish_Draft_BecomesActive_AndIncrementsVersion()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        var before = listing.Version;

        var result = listing.Publish();

        Assert.True(result.IsSuccess);
        Assert.Equal(ListingStatus.Active, listing.Status);
        Assert.Equal(before + 1, listing.Version);
    }

    [Theory]
    [InlineData(ListingStatus.Active)]
    [InlineData(ListingStatus.Reserved)]
    [InlineData(ListingStatus.Sold)]
    public void Publish_NonDraft_FailsWithNotDraft_AndKeepsState(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        var version = listing.Version;

        var result = listing.Publish();

        ResultAssert.Failed(result, ErrorType.Validation, "Listing.NotDraft");
        Assert.Equal(status, listing.Status);
        Assert.Equal(version, listing.Version);
    }

    // ---------- R2, R3, R4: Reserve ----------

    [Fact]
    public void Reserve_Active_CreatesReservationHoldingTheListing()
    {
        var seller = Guid.NewGuid();
        var buyer = Guid.NewGuid();
        var listing = TestData.InStatus(seller, ListingStatus.Active);
        var before = listing.Version;

        var result = listing.Reserve(buyer, Now);

        Assert.True(result.IsSuccess);
        var reservation = result.Value;
        Assert.Equal(ListingStatus.Reserved, listing.Status);
        Assert.Equal(before + 1, listing.Version);
        Assert.Equal(listing.Id, reservation.ListingId);
        Assert.Equal(buyer, reservation.BuyerId);
        Assert.Equal(ReservationStatus.Active, reservation.Status);
        Assert.Equal(Now, reservation.CreatedAt);
        Assert.Equal(Now.AddHours(48), reservation.ExpiresAt);
        Assert.Same(reservation, Assert.Single(listing.Reservations));
        Assert.Same(reservation, listing.CurrentReservation);
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Reserved)]
    public void Reserve_NotActive_FailsWithNotAvailable(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        var reservationsBefore = listing.Reservations.Count;
        var version = listing.Version;

        var result = listing.Reserve(Guid.NewGuid(), Now);

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.NotAvailable");
        Assert.Equal(status, listing.Status);
        Assert.Equal(version, listing.Version);
        Assert.Equal(reservationsBefore, listing.Reservations.Count);
    }

    [Fact]
    public void Reserve_Sold_FailsWithSold()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Sold);

        var result = listing.Reserve(Guid.NewGuid(), Now);

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.Sold");
        Assert.Equal(ListingStatus.Sold, listing.Status);
    }

    [Fact]
    public void Reserve_OwnListing_FailsWithOwnListing_AndKeepsState()
    {
        var seller = Guid.NewGuid();
        var listing = TestData.InStatus(seller, ListingStatus.Active);
        var version = listing.Version;

        var result = listing.Reserve(seller, Now);

        ResultAssert.Failed(result, ErrorType.Validation, "Reservation.OwnListing");
        Assert.Equal(ListingStatus.Active, listing.Status);
        Assert.Equal(version, listing.Version);
        Assert.Empty(listing.Reservations);
    }

    [Fact]
    public void Reservations_CannotBeModifiedFromOutside()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);
        var reservation = listing.Reserve(Guid.NewGuid(), Now).Value;

        Assert.False(listing.Reservations is List<Reservation>);
        Assert.Throws<NotSupportedException>(
            () => ((IList<Reservation>)listing.Reservations).Add(reservation));
    }

    // ---------- ReleaseReservation ----------

    [Fact]
    public void ReleaseReservation_Reserved_ReturnsToActive_AndIncrementsVersion()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);
        var before = listing.Version;

        var result = listing.ReleaseReservation();

        Assert.True(result.IsSuccess);
        Assert.Equal(ListingStatus.Active, listing.Status);
        Assert.Equal(before + 1, listing.Version);
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Active)]
    [InlineData(ListingStatus.Sold)]
    public void ReleaseReservation_NotReserved_FailsWithNotReserved(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);

        ResultAssert.Failed(listing.ReleaseReservation(), ErrorType.Conflict, "Listing.NotReserved");
        Assert.Equal(status, listing.Status);
    }

    // ---------- MarkSold ----------

    [Fact]
    public void MarkSold_Reserved_BecomesSold_AndRecordsPrice()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);
        var before = listing.Version;

        var result = listing.MarkSold(M(90m));

        Assert.True(result.IsSuccess);
        Assert.Equal(ListingStatus.Sold, listing.Status);
        Assert.Equal(90m, listing.SoldPrice!.Amount);
        Assert.Equal(before + 1, listing.Version);
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Active)]
    [InlineData(ListingStatus.Sold)]
    public void MarkSold_NotReserved_FailsWithNotReserved(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        var soldPriceBefore = listing.SoldPrice;

        ResultAssert.Failed(listing.MarkSold(M(90m)), ErrorType.Conflict, "Listing.NotReserved");
        Assert.Equal(status, listing.Status);
        Assert.Equal(soldPriceBefore, listing.SoldPrice);
    }

    [Fact]
    public void MarkSold_RejectsZeroPrice_AndKeepsReserved()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved);

        ResultAssert.Failed(listing.MarkSold(Money.Zero), ErrorType.Validation, "Listing.SoldPriceInvalid");
        Assert.Equal(ListingStatus.Reserved, listing.Status);
        Assert.Null(listing.SoldPrice);
    }

    // ---------- Update / editable ----------

    [Theory]
    [InlineData(ListingStatus.Draft, true)]
    [InlineData(ListingStatus.Active, true)]
    [InlineData(ListingStatus.Reserved, false)]
    [InlineData(ListingStatus.Sold, false)]
    public void IsEditable_DependsOnStatus(ListingStatus status, bool expected)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);

        Assert.Equal(expected, listing.IsEditable);
        Assert.Equal(expected, listing.EnsureEditable().IsSuccess);
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Active)]
    public void Update_EditableListing_ChangesFields_AndIncrementsVersion(ListingStatus status)
    {
        var seller = Guid.NewGuid();
        var listing = TestData.InStatus(seller, status);
        var before = listing.Version;

        var result = listing.Update("  New title ", Category.Laptops, Condition.Worn, M(80m), M(250m), 24);

        Assert.True(result.IsSuccess);
        Assert.Equal("New title", listing.Title);
        Assert.Equal(Category.Laptops, listing.Category);
        Assert.Equal(Condition.Worn, listing.Condition);
        Assert.Equal(80m, listing.AskingPrice.Amount);
        Assert.Equal(250m, listing.OriginalPrice.Amount);
        Assert.Equal(24, listing.AgeInMonths);
        Assert.Equal(before + 1, listing.Version);

        // Seller, status and sold price can never change through Update.
        Assert.Equal(seller, listing.SellerId);
        Assert.Equal(status, listing.Status);
        Assert.Null(listing.SoldPrice);
    }

    [Theory]
    [InlineData(ListingStatus.Reserved)]
    [InlineData(ListingStatus.Sold)]
    public void Update_ReservedOrSold_FailsWithNotEditable_AndKeepsFields(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        var title = listing.Title;
        var version = listing.Version;

        var result = listing.Update("New title", Category.Laptops, Condition.Worn, M(80m), M(250m), 24);

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.NotEditable");
        Assert.Equal(title, listing.Title);
        Assert.Equal(version, listing.Version);
    }

    [Fact]
    public void Update_InvalidData_FailsAndKeepsState()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        var version = listing.Version;

        var result = listing.Update("", Category.Laptops, Condition.Worn, M(80m), M(250m), 24);

        ResultAssert.Failed(result, ErrorType.Validation, "Listing.TitleInvalid");
        Assert.Equal("Calculus book", listing.Title);
        Assert.Equal(version, listing.Version);
    }

    // ---------- Version (R8 token) ----------

    [Fact]
    public void Version_IncrementsOnEveryStateChange()
    {
        var seller = Guid.NewGuid();
        var listing = TestData.Draft(seller);
        Assert.Equal(1, listing.Version);

        listing.Publish();
        Assert.Equal(2, listing.Version);

        listing.Reserve(Guid.NewGuid(), Now);
        Assert.Equal(3, listing.Version);

        listing.MarkSold(M(90m));
        Assert.Equal(4, listing.Version);
    }
}
