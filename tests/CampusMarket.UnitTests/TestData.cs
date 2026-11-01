using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.ValueObjects;

namespace CampusMarket.UnitTests;

/// <summary>Small hand-written builders shared by the repository and handler tests.</summary>
internal static class TestData
{
    private static readonly Guid OtherBuyerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public static Member NewMember(string name = "Ana Gomez", string email = "ana@campus.edu")
        => Member.Create(name, email).Value;

    public static Listing Draft(
        Guid sellerId,
        string title = "Calculus book",
        decimal askingPrice = 100m,
        decimal originalPrice = 200m,
        int ageInMonths = 12)
        => Listing.CreateDraft(
            sellerId,
            title,
            Category.Textbooks,
            Condition.Good,
            Money.Create(askingPrice).Value,
            Money.Create(originalPrice).Value,
            ageInMonths).Value;

    /// <summary>
    /// Test-only helper: the domain entities have private setters, so scenarios that need
    /// two instances with the same Id (duplicate-Id tests) set it through reflection.
    /// </summary>
    public static T WithId<T>(T entity, Guid id) where T : class
    {
        typeof(T).GetProperty("Id")!.SetValue(entity, id);
        return entity;
    }

    /// <summary>Builds a listing already placed in the requested lifecycle state.</summary>
    public static Listing InStatus(Guid sellerId, ListingStatus status)
    {
        var listing = Draft(sellerId);

        switch (status)
        {
            case ListingStatus.Draft:
                break;
            case ListingStatus.Active:
                listing.Publish();
                break;
            case ListingStatus.Reserved:
                listing.Publish();
                listing.Reserve(OtherBuyerId, Now);
                break;
            case ListingStatus.Sold:
                listing.Publish();
                var reservation = listing.Reserve(OtherBuyerId, Now).Value;
                listing.MarkSold(reservation, listing.AskingPrice);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown listing status.");
        }

        return listing;
    }
}
