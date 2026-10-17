using CampusMarket.Api.Domain;

namespace CampusMarket.UnitTests;

/// <summary>Small hand-written builders shared by the repository and handler tests.</summary>
internal static class TestData
{
    private static readonly Guid OtherBuyerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static Member NewMember(string name = "Ana Gomez", string email = "ana@campus.edu")
        => Member.Create(name, email);

    public static Listing Draft(
        Guid sellerId,
        string title = "Calculus book",
        decimal askingPrice = 100m,
        decimal originalPrice = 200m,
        int ageInMonths = 12)
        => Listing.CreateDraft(sellerId, title, Category.Textbooks, Condition.Good, askingPrice, originalPrice, ageInMonths);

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
                listing.Reserve(OtherBuyerId);
                break;
            case ListingStatus.Sold:
                listing.Publish();
                listing.Reserve(OtherBuyerId);
                listing.MarkSold(listing.AskingPrice);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown listing status.");
        }

        return listing;
    }
}
