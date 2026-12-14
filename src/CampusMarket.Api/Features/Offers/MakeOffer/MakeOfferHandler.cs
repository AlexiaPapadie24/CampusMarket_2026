using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Offers;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Offers.MakeOffer;

/// <summary>A buyer offers a lower price for an Active listing. One open offer per buyer and listing.</summary>
public sealed class MakeOfferHandler : ICommandHandler<MakeOfferCommand, OfferResponse>
{
    private readonly IListingRepository _listings;
    private readonly IOfferRepository _offers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public MakeOfferHandler(IListingRepository listings, IOfferRepository offers, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _listings = listings;
        _offers = offers;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<Result<OfferResponse>> HandleAsync(MakeOfferCommand command, CancellationToken cancellationToken = default)
    {
        var listing = await _listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (!listing.IsSuccess)
            return Result<OfferResponse>.Failure(listing.Error!);

        var existing = await _offers.GetByListingIdAsync(command.ListingId, cancellationToken);
        if (existing.Any(o => o.BuyerId == command.BuyerId && o.IsOpen))
            return Result<OfferResponse>.Failure(Error.Conflict(
                "Offer.AlreadyOpen",
                "You already have an open offer for this listing. Wait for the seller's answer."));

        // The domain checks the listing status, the owner and the amount.
        var offer = Offer.Create(listing.Value, command.BuyerId, command.Amount, _timeProvider.GetUtcNow());
        if (!offer.IsSuccess)
            return Result<OfferResponse>.Failure(offer.Error!);

        await _offers.AddAsync(offer.Value, cancellationToken);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<OfferResponse>.Failure(saved.Error!);

        return Result<OfferResponse>.Success(OfferResponse.FromDomain(offer.Value));
    }
}
