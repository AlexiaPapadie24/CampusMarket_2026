using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Offers;
using CampusMarket.Api.Features.Reservations.ReserveListing;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Offers.RespondToOffer;

/// <summary>
/// Accept, reject or counter an offer. Whose turn it is: the seller after an offer, the buyer after a counter.
/// Accepting reserves the listing for the buyer through the ReserveListing slice, so every reservation
/// rule (Active listing, at most 3 active reservations, 48 hours, Version) still applies.
/// </summary>
public sealed class RespondToOfferHandler : ICommandHandler<RespondToOfferCommand, OfferResponse>
{
    private readonly IOfferRepository _offers;
    private readonly IListingRepository _listings;
    private readonly ReserveListingHandler _reserve;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public RespondToOfferHandler(
        IOfferRepository offers,
        IListingRepository listings,
        ReserveListingHandler reserve,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _offers = offers;
        _listings = listings;
        _reserve = reserve;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<Result<OfferResponse>> HandleAsync(RespondToOfferCommand command, CancellationToken cancellationToken = default)
    {
        var found = await _offers.GetByIdAsync(command.OfferId, cancellationToken);
        if (!found.IsSuccess)
            return Result<OfferResponse>.Failure(found.Error!);

        var offer = found.Value;
        var now = _timeProvider.GetUtcNow();

        var answered = command.Answer switch
        {
            OfferAnswer.Accept => await AcceptAsync(offer, command.MemberId, now, cancellationToken),
            OfferAnswer.Counter => await CounterAsync(offer, command, now, cancellationToken),
            _ => offer.Reject(command.MemberId, now)
        };
        if (!answered.IsSuccess)
            return Result<OfferResponse>.Failure(answered.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<OfferResponse>.Failure(saved.Error!);

        return Result<OfferResponse>.Success(OfferResponse.FromDomain(offer));
    }

    // Reserve first (it checks the listing and the buyer), then mark the offer accepted
    // and close the other open offers for the same listing.
    private async Task<Result> AcceptAsync(Offer offer, Guid memberId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var allowed = offer.CanAnswer(memberId);
        if (!allowed.IsSuccess)
            return allowed;

        var reserved = await _reserve.HandleAsync(new ReserveListingCommand(offer.ListingId, offer.BuyerId), cancellationToken);
        if (!reserved.IsSuccess)
            return Result.Failure(reserved.Error!);

        var accepted = offer.Accept(memberId, now);
        if (!accepted.IsSuccess)
            return accepted;

        var others = await _offers.GetByListingIdAsync(offer.ListingId, cancellationToken);
        foreach (var other in others.Where(o => o.Id != offer.Id))
            other.Close(now);

        return Result.Success();
    }

    private async Task<Result> CounterAsync(Offer offer, RespondToOfferCommand command, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var listing = await _listings.GetByIdAsync(offer.ListingId, cancellationToken);
        if (!listing.IsSuccess)
            return Result.Failure(listing.Error!);

        return offer.Counter(command.MemberId, command.CounterAmount ?? 0m, listing.Value.AskingPrice.Amount, now);
    }
}
