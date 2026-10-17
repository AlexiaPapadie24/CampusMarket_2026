using CampusMarket.Api.Common;

namespace CampusMarket.Api.Domain;

/// <summary>
/// Listing aggregate. <see cref="Version"/> is the optimistic concurrency token and is
/// incremented by the domain on every state change (including edits).
/// </summary>
public class Listing
{
    public Guid Id { get; set; }
    public Guid SellerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public Category Category { get; set; }
    public Condition Condition { get; set; }
    public decimal AskingPrice { get; set; }
    public decimal OriginalPrice { get; set; }
    public int AgeInMonths { get; set; }
    public ListingStatus Status { get; set; }
    public decimal? SoldPrice { get; set; }
    public int Version { get; set; }

    /// <summary>A listing is editable while it is Draft or Active.</summary>
    public bool IsEditable => Status is ListingStatus.Draft or ListingStatus.Active;

    public static Listing CreateDraft(
        Guid sellerId,
        string title,
        Category category,
        Condition condition,
        decimal askingPrice,
        decimal originalPrice,
        int ageInMonths) => new()
        {
            Id = Guid.NewGuid(),
            SellerId = sellerId,
            Title = title.Trim(),
            Category = category,
            Condition = condition,
            AskingPrice = askingPrice,
            OriginalPrice = originalPrice,
            AgeInMonths = ageInMonths,
            Status = ListingStatus.Draft,
            SoldPrice = null,
            Version = 1
        };

    /// <summary>R1 — only a Draft listing can be published.</summary>
    public Result Publish()
    {
        if (Status != ListingStatus.Draft)
            return Result.Failure(Error.Validation("Only a draft listing can be published.", "Listing.NotDraft"));

        Status = ListingStatus.Active;
        Version++;
        return Result.Success();
    }

    /// <summary>R2, R3, R4 — only an Active listing can be reserved, never your own, never a sold one.</summary>
    public Result Reserve(Guid buyerId)
    {
        if (Status == ListingStatus.Sold)
            return Result.Failure(Error.Conflict("Listing.Sold", "A sold listing cannot be reserved."));

        if (Status != ListingStatus.Active)
            return Result.Failure(Error.Conflict("Listing.NotAvailable", "Only an active listing can be reserved."));

        if (SellerId == buyerId)
            return Result.Failure(Error.Validation("A seller cannot reserve their own listing.", "Reservation.OwnListing"));

        Status = ListingStatus.Reserved;
        Version++;
        return Result.Success();
    }

    /// <summary>Returns a Reserved listing to Active (cancellation or reservation expiry).</summary>
    public Result ReleaseReservation()
    {
        if (Status != ListingStatus.Reserved)
            return Result.Failure(Error.Conflict("Listing.NotReserved", "Only a reserved listing can be released."));

        Status = ListingStatus.Active;
        Version++;
        return Result.Success();
    }

    /// <summary>R7 — a Reserved listing becomes Sold and records the final price.</summary>
    public Result MarkSold(decimal price)
    {
        if (Status != ListingStatus.Reserved)
            return Result.Failure(Error.Conflict("Listing.NotReserved", "Only a reserved listing can be sold."));

        Status = ListingStatus.Sold;
        SoldPrice = price;
        Version++;
        return Result.Success();
    }

    /// <summary>
    /// Updates the editable fields. SellerId, Status and SoldPrice can never change here.
    /// Only allowed for Draft or Active listings; Reserved/Sold fail with Listing.NotEditable.
    /// </summary>
    public Result Update(
        string title,
        Category category,
        Condition condition,
        decimal askingPrice,
        decimal originalPrice,
        int ageInMonths)
    {
        var editable = EnsureEditable();
        if (!editable.IsSuccess)
            return editable;

        Title = title.Trim();
        Category = category;
        Condition = condition;
        AskingPrice = askingPrice;
        OriginalPrice = originalPrice;
        AgeInMonths = ageInMonths;
        Version++;
        return Result.Success();
    }

    /// <summary>Shared state guard for Update and Delete.</summary>
    public Result EnsureEditable() => IsEditable
        ? Result.Success()
        : Result.Failure(Error.Conflict("Listing.NotEditable", "A reserved or sold listing cannot be modified or deleted."));
}
