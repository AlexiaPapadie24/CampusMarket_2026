using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Offers.GetMyOffers;
using CampusMarket.Api.Infrastructure;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Offers;

public class GetMyOffersHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Given_OffersOfSeveralMembers_When_Getting_Then_ReturnsOnlyMineNewestFirst()
    {
        var offers = new InMemoryOfferRepository();
        var sellerId = Guid.NewGuid();
        var buyerId = Guid.NewGuid();
        var listing = TestData.InStatus(sellerId, ListingStatus.Active);
        var older = Offer.Create(listing, buyerId, 60m, Now).Value;
        var newer = Offer.Create(listing, buyerId, 70m, Now.AddHours(1)).Value;
        var stranger = Offer.Create(TestData.InStatus(Guid.NewGuid(), ListingStatus.Active), Guid.NewGuid(), 50m, Now).Value;
        await offers.AddAsync(older);
        await offers.AddAsync(newer);
        await offers.AddAsync(stranger);

        var asBuyer = await new GetMyOffersHandler(offers).HandleAsync(new GetMyOffersQuery(buyerId));
        var asSeller = await new GetMyOffersHandler(offers).HandleAsync(new GetMyOffersQuery(sellerId));

        (asBuyer.Value.Select(o => o.Id)).Should().Equal(newer.Id, older.Id);
        (asSeller.Value.Select(o => o.Id)).Should().Equal(newer.Id, older.Id);
    }
}
