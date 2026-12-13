namespace CampusMarket.Api.Domain;

/// <summary>
/// Pending: the buyer made an offer, the seller answers.
/// Countered: the seller answered with another price, the buyer answers.
/// Accepted: a price was agreed and the listing is reserved for the buyer.
/// Rejected: declined by one side, or closed because the listing was reserved by someone else.
/// </summary>
public enum OfferStatus
{
    Pending,
    Countered,
    Accepted,
    Rejected
}
