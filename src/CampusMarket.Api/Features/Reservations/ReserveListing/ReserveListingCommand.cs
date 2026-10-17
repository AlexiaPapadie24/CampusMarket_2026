namespace CampusMarket.Api.Features.Reservations.ReserveListing;

public sealed record ReserveListingCommand(Guid ListingId, Guid BuyerId);
