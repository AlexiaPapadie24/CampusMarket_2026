using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Listings.CreateListing;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Features.Listings;

public class CreateListingHandlerTests
{
    private readonly InMemoryListingRepository _listings = new();
    private readonly InMemoryMemberRepository _members = new();
    private readonly CreateListingHandler _handler;

    public CreateListingHandlerTests()
    {
        _handler = new CreateListingHandler(_listings, _members, new InMemoryUnitOfWork());
    }

    private async Task<Guid> AddSellerAsync()
    {
        var seller = TestData.NewMember();
        await _members.AddAsync(seller);
        return seller.Id;
    }

    private static CreateListingCommand Command(
        Guid sellerId,
        string title = "Laptop Dell",
        decimal askingPrice = 1800m,
        decimal originalPrice = 3500m)
        => new(sellerId, title, Category.Laptops, Condition.Good, originalPrice, askingPrice, AgeInMonths: 24);

    [Fact]
    public async Task Given_CreateListing_When_Handling_Then_CreatesDraftAndStoresItWhenDataIsValid()
    {
        var sellerId = await AddSellerAsync();

        var result = await _handler.HandleAsync(Command(sellerId));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Status).Should().Be(ListingStatus.Draft);
        (result.Value.Version).Should().Be(1);
        (result.Value.SellerId).Should().Be(sellerId);
        (result.Value.AskingPrice).Should().Be(1800m);
        (result.Value.OriginalPrice).Should().Be(3500m);

        var stored = await _listings.GetByIdAsync(result.Value.Id);
        (stored.IsSuccess).Should().BeTrue();
    }

    [Fact]
    public async Task Given_CreateListing_When_Handling_Then_ReturnsNotFoundWhenSellerDoesNotExist()
    {
        var result = await _handler.HandleAsync(Command(Guid.NewGuid()));

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.NotFound);
        (result.Error.Code).Should().Be("Member.NotFound");
        (await _listings.GetAllAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_CreateListing_When_Handling_Then_ReturnsValidationErrorWhenTitleIsEmpty()
    {
        var sellerId = await AddSellerAsync();

        var result = await _handler.HandleAsync(Command(sellerId, title: ""));

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.Validation);
        (result.Error.Code).Should().Be("Validation.Invalid");
        (await _listings.GetAllAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_CreateListing_When_Handling_Then_ReturnsValidationErrorWhenAskingPriceIsZero()
    {
        var sellerId = await AddSellerAsync();

        var result = await _handler.HandleAsync(Command(sellerId, askingPrice: 0m));

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.Validation);
        (result.Error.Code).Should().Be("Validation.Invalid");
    }

    [Fact]
    public async Task Given_CreateListing_When_Handling_Then_TrimsTitle()
    {
        var sellerId = await AddSellerAsync();

        var result = await _handler.HandleAsync(Command(sellerId, title: "   Lab coat   "));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Title).Should().Be("Lab coat");
    }

    [Fact]
    public void Given_CreateListing_When_MappingResponse_Then_CopiesListingFieldsAndPricesAsNumbers()
    {
        var listing = TestData.Draft(Guid.NewGuid(), title: "Calculus book", askingPrice: 100m, originalPrice: 200m);

        var response = CreateListingResponse.FromDomain(listing);

        (response.Id).Should().Be(listing.Id);
        (response.SellerId).Should().Be(listing.SellerId);
        (response.Title).Should().Be("Calculus book");
        (response.AskingPrice).Should().Be(100m);
        (response.OriginalPrice).Should().Be(200m);
        (response.Status).Should().Be(ListingStatus.Draft);
        (response.Version).Should().Be(1);
    }

    [Fact]
    public async Task Given_CreateListing_When_Handling_Then_ReturnsMoneyErrorWhenAskingPriceExceedsTheLimit()
    {
        var sellerId = await AddSellerAsync();

        var result = await _handler.HandleAsync(Command(sellerId, askingPrice: 1_000_001m));

        ResultAssert.Failed(result, ErrorType.Validation, "Money.TooLarge");
    }

    [Fact]
    public async Task Given_CreateListing_When_Handling_Then_ReturnsMoneyErrorWhenOriginalPriceExceedsTheLimit()
    {
        var sellerId = await AddSellerAsync();
        var command = new CreateListingCommand(
            sellerId, "Laptop", Category.Laptops, Condition.Good,
            OriginalPrice: 1_000_001m, AskingPrice: 10m, AgeInMonths: 1);

        var result = await _handler.HandleAsync(command);

        ResultAssert.Failed(result, ErrorType.Validation, "Money.TooLarge");
    }

    [Fact]
    public async Task Given_CreateListing_When_Handling_Then_ReturnsRepositoryErrorWhenAddFails()
    {
        var sellerId = await AddSellerAsync();
        var failing = new FailingListingRepository(_listings)
        {
            AddError = Error.Conflict("Listing.DuplicateId", "duplicate")
        };
        var handler = new CreateListingHandler(failing, _members, new InMemoryUnitOfWork());

        var result = await handler.HandleAsync(Command(sellerId));

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.DuplicateId");
    }

    [Fact]
    public async Task Given_CreateListing_When_Handling_Then_ReturnsSaveErrorWhenUnitOfWorkFails()
    {
        var sellerId = await AddSellerAsync();
        var handler = new CreateListingHandler(
            _listings, _members,
            new FailingUnitOfWork(Error.Conflict("Persistence.Conflict", "commit failed")));

        var result = await handler.HandleAsync(Command(sellerId));

        ResultAssert.Failed(result, ErrorType.Conflict, "Persistence.Conflict");
    }
}
