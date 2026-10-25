using CampusMarket.Api.Common;

namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>
/// Error factories shared by the EF repositories and the unit of work. Codes, types and
/// messages are identical to the InMemory repositories, so clients see the same contract
/// whichever provider is configured.
/// </summary>
internal static class EfErrors
{
    // Listing
    public static Error ListingDuplicateId(Guid id)
        => Error.Conflict("Listing.DuplicateId", $"A listing with id '{id}' already exists.");

    public static Error ListingNotFound(Guid id)
        => Error.NotFound("Listing.NotFound", $"Listing '{id}' was not found.");

    public static Error ListingConcurrencyConflict(Guid id)
        => Error.Conflict("Listing.ConcurrencyConflict", $"Listing '{id}' was modified by another operation.");

    // Member
    public static Error MemberDuplicateId(Guid id)
        => Error.Conflict("Member.DuplicateId", $"A member with id '{id}' already exists.");

    public static Error MemberEmailExists(string email)
        => Error.Conflict("Member.EmailExists", $"Email '{email}' is already registered.");

    public static Error MemberNotFound(Guid id)
        => Error.NotFound("Member.NotFound", $"Member '{id}' was not found.");

    public static Error MemberNotFoundByEmail(string email)
        => Error.NotFound("Member.NotFound", $"Member with email '{email}' was not found.");

    public static Error MemberConcurrencyConflict(Guid id)
        => Error.Conflict("Member.ConcurrencyConflict", $"Member '{id}' was modified by another operation.");

    // Reservation
    public static Error ReservationDuplicateId(Guid id)
        => Error.Conflict("Reservation.DuplicateId", $"A reservation with id '{id}' already exists.");

    public static Error ReservationNotFound(Guid id)
        => Error.NotFound("Reservation.NotFound", $"Reservation '{id}' was not found.");

    public static Error ReservationNoActiveForListing(Guid listingId)
        => Error.NotFound("Reservation.NotFound", $"No active reservation was found for listing '{listingId}'.");

    public static Error ReservationConcurrencyConflict(Guid id)
        => Error.Conflict("Reservation.ConcurrencyConflict", $"Reservation '{id}' was modified by another operation.");
}
