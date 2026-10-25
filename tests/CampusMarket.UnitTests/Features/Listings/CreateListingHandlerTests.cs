using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Listings.CreateListing;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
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
    public async Task HandleAsync_CreatesDraftAndStoresIt_WhenDataIsValid()
    {
        var sellerId = await AddSellerAsync();

        var result = await _handler.HandleAsync(Command(sellerId));

        Assert.True(result.IsSuccess);
        Assert.Equal(ListingStatus.Draft, result.Value.Status);
        Assert.Equal(1, result.Value.Version);
        Assert.Equal(sellerId, result.Value.SellerId);
        Assert.Equal(1800m, result.Value.AskingPrice);
        Assert.Equal(3500m, result.Value.OriginalPrice);

        var stored = await _listings.GetByIdAsync(result.Value.Id);
        Assert.True(stored.IsSuccess);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenSellerDoesNotExist()
    {
        var result = await _handler.HandleAsync(Command(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Equal("Member.NotFound", result.Error.Code);
        Assert.Empty(await _listings.GetAllAsync());
    }

    [Fact]
    public async Task HandleAsync_ReturnsValidationError_WhenTitleIsEmpty()
    {
        var sellerId = await AddSellerAsync();

        var result = await _handler.HandleAsync(Command(sellerId, title: ""));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal("Validation.Invalid", result.Error.Code);
        Assert.Empty(await _listings.GetAllAsync());
    }

    [Fact]
    public async Task HandleAsync_ReturnsValidationError_WhenAskingPriceIsZero()
    {
        var sellerId = await AddSellerAsync();

        var result = await _handler.HandleAsync(Command(sellerId, askingPrice: 0m));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal("Listing.AskingPriceInvalid", result.Error.Code);
    }

    [Fact]
    public async Task HandleAsync_TrimsTitle()
    {
        var sellerId = await AddSellerAsync();

        var result = await _handler.HandleAsync(Command(sellerId, title: "   Lab coat   "));

        Assert.True(result.IsSuccess);
        Assert.Equal("Lab coat", result.Value.Title);
    }

    [Fact]
    public void Response_CopiesListingFieldsAndPricesAsNumbers()
    {
        var listing = TestData.Draft(Guid.NewGuid(), title: "Calculus book", askingPrice: 100m, originalPrice: 200m);

        var response = CreateListingResponse.FromDomain(listing);

        Assert.Equal(listing.Id, response.Id);
        Assert.Equal(listing.SellerId, response.SellerId);
        Assert.Equal("Calculus book", response.Title);
        Assert.Equal(100m, response.AskingPrice);
        Assert.Equal(200m, response.OriginalPrice);
        Assert.Equal(ListingStatus.Draft, response.Status);
        Assert.Equal(1, response.Version);
    }

    [Fact]
    public async Task HandleAsync_ReturnsMoneyError_WhenAskingPriceExceedsTheLimit()
    {
        var sellerId = await AddSellerAsync();

        var result = await _handler.HandleAsync(Command(sellerId, askingPrice: 1_000_001m));

        ResultAssert.Failed(result, ErrorType.Validation, "Money.TooLarge");
    }

    [Fact]
    public async Task HandleAsync_ReturnsMoneyError_WhenOriginalPriceExceedsTheLimit()
    {
        var sellerId = await AddSellerAsync();
        var command = new CreateListingCommand(
            sellerId, "Laptop", Category.Laptops, Condition.Good,
            OriginalPrice: 1_000_001m, AskingPrice: 10m, AgeInMonths: 1);

        var result = await _handler.HandleAsync(command);

        ResultAssert.Failed(result, ErrorType.Validation, "Money.TooLarge");
    }

    [Fact]
    public async Task HandleAsync_ReturnsRepositoryError_WhenAddFails()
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
    public async Task HandleAsync_ReturnsSaveError_WhenUnitOfWorkFails()
    {
        var sellerId = await AddSellerAsync();
        var handler = new CreateListingHandler(
            _listings, _members,
            new FailingUnitOfWork(Error.Conflict("Persistence.Conflict", "commit failed")));

        var result = await handler.HandleAsync(Command(sellerId));

        ResultAssert.Failed(result, ErrorType.Conflict, "Persistence.Conflict");
    }
}
