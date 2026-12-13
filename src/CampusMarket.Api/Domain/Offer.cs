using CampusMarket.Api.Common;

namespace CampusMarket.Api.Domain;

/// <summary>
/// A price negotiation between a buyer and the seller of one listing.
/// The buyer offers a price lower than the asking price; the seller accepts, rejects or counters;
/// after a counter it is the buyer's turn to accept or reject. Accepting reserves the listing.
/// </summary>
public class Offer
{
    public Guid Id { get; private set; }
    public Guid ListingId { get; private set; }
    public Guid BuyerId { get; private set; }
    public Guid SellerId { get; private set; }
    public decimal Amount { get; private set; }            // the buyer's offer
    public decimal? CounterAmount { get; private set; }    // the seller's answer, if any
    public OfferStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Offer() { } // EF Core

    public bool IsOpen => Status is OfferStatus.Pending or OfferStatus.Countered;

    /// <summary>Who has to answer now: the seller after an offer, the buyer after a counter.</summary>
    public Guid WaitingFor => Status == OfferStatus.Pending ? SellerId : BuyerId;

    /// <summary>The price both sides agreed on (only for an accepted offer).</summary>
    public decimal? AgreedPrice => Status == OfferStatus.Accepted ? CounterAmount ?? Amount : null;

    public static Result<Offer> Create(Listing listing, Guid buyerId, decimal amount, DateTimeOffset now)
    {
        if (listing.Status != ListingStatus.Active)
            return Result<Offer>.Failure(Error.Conflict("Offer.ListingNotActive", "You can only make an offer on a listing that is on the board."));
        if (listing.SellerId == buyerId)
            return Result<Offer>.Failure(Error.Validation("You cannot make an offer on your own listing.", "Offer.OwnListing"));
        if (amount <= 0)
            return Result<Offer>.Failure(Error.Validation("The offer must be greater than zero.", "Offer.AmountInvalid"));
        if (amount >= listing.AskingPrice.Amount)
            return Result<Offer>.Failure(Error.Validation("The offer must be lower than the asking price.", "Offer.NotBelowAskingPrice"));

        return Result<Offer>.Success(new Offer
        {
            Id = Guid.NewGuid(),
            ListingId = listing.Id,
            BuyerId = buyerId,
            SellerId = listing.SellerId,
            Amount = amount,
            Status = OfferStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now
        });
    }

    /// <summary>Checks, without changing anything, that this member may answer now.</summary>
    public Result CanAnswer(Guid memberId)
    {
        if (memberId != BuyerId && memberId != SellerId)
            return Result.Failure(Error.Forbidden("Offer.NotParticipant", "Only the buyer and the seller can answer this offer."));
        if (!IsOpen)
            return Result.Failure(Error.Conflict("Offer.Closed", "This offer is already closed."));
        if (memberId != WaitingFor)
            return Result.Failure(Error.Conflict("Offer.NotYourTurn", "It is the other side's turn to answer."));
        return Result.Success();
    }

    public Result Accept(Guid memberId, DateTimeOffset now)
    {
        var allowed = CanAnswer(memberId);
        if (!allowed.IsSuccess)
            return allowed;

        Status = OfferStatus.Accepted;
        UpdatedAt = now;
        return Result.Success();
    }

    /// <summary>The side whose turn it is declines; the buyer may also withdraw an offer that waits for the seller.</summary>
    public Result Reject(Guid memberId, DateTimeOffset now)
    {
        var buyerWithdraws = memberId == BuyerId && Status == OfferStatus.Pending;
        var allowed = buyerWithdraws ? Result.Success() : CanAnswer(memberId);
        if (!allowed.IsSuccess)
            return allowed;

        Status = OfferStatus.Rejected;
        UpdatedAt = now;
        return Result.Success();
    }

    /// <summary>Only the seller counters, with a price between the buyer's offer and the asking price.</summary>
    public Result Counter(Guid memberId, decimal amount, decimal askingPrice, DateTimeOffset now)
    {
        var allowed = CanAnswer(memberId);
        if (!allowed.IsSuccess)
            return allowed;
        if (memberId != SellerId)
            return Result.Failure(Error.Validation("Only the seller can make a counter-offer.", "Offer.OnlySellerCounters"));
        if (amount <= Amount || amount >= askingPrice)
            return Result.Failure(Error.Validation(
                "A counter-offer must be higher than the buyer's offer and lower than the asking price.",
                "Offer.CounterOutOfRange"));

        CounterAmount = amount;
        Status = OfferStatus.Countered;
        UpdatedAt = now;
        return Result.Success();
    }

    /// <summary>Closes an open offer because the listing was reserved for another offer.</summary>
    public void Close(DateTimeOffset now)
    {
        if (!IsOpen)
            return;

        Status = OfferStatus.Rejected;
        UpdatedAt = now;
    }
}
