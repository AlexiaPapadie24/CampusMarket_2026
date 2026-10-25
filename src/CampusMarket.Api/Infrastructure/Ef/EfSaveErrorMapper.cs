using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>
/// Translates the expected failures of <c>SaveChangesAsync</c> (optimistic concurrency and
/// unique-constraint violations) into the established <see cref="Error"/> contract. Anything
/// else is not an expected business outcome and keeps surfacing as an exception.
/// </summary>
internal static class EfSaveErrorMapper
{
    /// <summary>SQLITE_CONSTRAINT: the primary result code of every constraint violation.</summary>
    private const int SqliteConstraint = 19;

    /// <summary>
    /// A stale Listing.Version, or a row that changed or disappeared under an update/delete,
    /// affects zero rows: the equivalent of the InMemory <c>*.ConcurrencyConflict</c>.
    /// </summary>
    public static bool TryMapConcurrency(DbUpdateConcurrencyException exception, out Error error)
    {
        foreach (var entry in exception.Entries)
        {
            switch (entry.Entity)
            {
                case Listing listing:
                    error = EfErrors.ListingConcurrencyConflict(listing.Id);
                    return true;
                case Member member:
                    error = EfErrors.MemberConcurrencyConflict(member.Id);
                    return true;
                case Reservation reservation:
                    error = EfErrors.ReservationConcurrencyConflict(reservation.Id);
                    return true;
            }
        }

        error = null!;
        return false;
    }

    /// <summary>
    /// A duplicate primary key or a duplicate email that raced past the repositories' own checks
    /// and hit the database constraint.
    /// </summary>
    public static bool TryMapConstraint(DbUpdateException exception, out Error error)
    {
        error = null!;

        if (exception.InnerException is not SqliteException sqlite || sqlite.SqliteErrorCode != SqliteConstraint)
            return false;

        var entities = exception.Entries.Select(e => e.Entity).ToList();

        if (Violates(sqlite, EfSchema.MembersTable, nameof(Member.Email))
            || sqlite.Message.Contains(EfSchema.MemberEmailIndex, StringComparison.Ordinal))
        {
            var member = entities.OfType<Member>().FirstOrDefault();
            if (member is null) return false;

            error = EfErrors.MemberEmailExists(member.Email.Value);
            return true;
        }

        if (Violates(sqlite, EfSchema.MembersTable, nameof(Member.Id)))
        {
            var member = entities.OfType<Member>().FirstOrDefault();
            if (member is null) return false;

            error = EfErrors.MemberDuplicateId(member.Id);
            return true;
        }

        if (Violates(sqlite, EfSchema.ListingsTable, nameof(Listing.Id)))
        {
            var listing = entities.OfType<Listing>().FirstOrDefault();
            if (listing is null) return false;

            error = EfErrors.ListingDuplicateId(listing.Id);
            return true;
        }

        if (Violates(sqlite, EfSchema.ReservationsTable, nameof(Reservation.Id)))
        {
            var reservation = entities.OfType<Reservation>().FirstOrDefault();
            if (reservation is null) return false;

            error = EfErrors.ReservationDuplicateId(reservation.Id);
            return true;
        }

        return false;
    }

    // SQLite reports the violated columns as "UNIQUE constraint failed: <Table>.<Column>".
    private static bool Violates(SqliteException exception, string table, string column)
        => exception.Message.Contains($"{table}.{column}", StringComparison.Ordinal);
}
