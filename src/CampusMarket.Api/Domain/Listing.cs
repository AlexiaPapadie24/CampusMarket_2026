using CampusMarket.Api.Common;
using CampusMarket.Api.Domain.ValueObjects;

namespace CampusMarket.Api.Domain;

public sealed class Listing
{
    public const int MinTitleLength = 3;
    public const int MaxTitleLength = 100;
    public const int MaxAgeInMonths = 600;

    private readonly List<Reservation> _reservations = new();

    // The in-memory provider is a singleton and shares each Listing instance between requests.
    // Serialising state transitions makes R8 hold there too; EF Core keeps its Version token.
    private readonly object _gate = new();

    public Guid Id { get; private set; }
    public Guid SellerId { get; private set; }
    public string Title { get; private set; } = default!;
    public Category Category { get; private set; }
    public Condition Condition { get; private set; }
    public Money AskingPrice { get; private set; } = default!;
    public Money OriginalPrice { get; private set; } = default!;
    public int AgeInMonths { get; private set; }
    public ListingStatus Status { get; private set; }
    public Money? SoldPrice { get; private set; }

    /// <summary>Optimistic concurrency token (R8). Incremented on every state change.</summary>
    public int Version { get; private set; }

    /// <summary>Read-only view; the collection can only change through the aggregate's methods.</summary>
    public IReadOnlyList<Reservation> Reservations
    {
        get
        {
            lock (_gate)
                return _reservations.ToList().AsReadOnly();
        }
    }

    /// <summary>The reservation currently holding the listing (Status = Active), if any.</summary>
    public Reservation? CurrentReservation
    {
        get
        {
            lock (_gate)
                return _reservations.FirstOrDefault(r => r.Status == ReservationStatus.Active);
        }
    }

    private Listing() { } // EF Core

    public static Result<Listing> CreateDraft(
        Guid sellerId, string? title, Category category, Condition condition,
        Money askingPrice, Money originalPrice, int ageInMonths)
    {
        if (sellerId == Guid.Empty)
            return Result<Listing>.Failure(Error.Validation("Seller is required.", "Listing.SellerRequired"));

        var validation = Validate(title, category, condition, askingPrice, originalPrice, ageInMonths);
        if (!validation.IsSuccess)
            return Result<Listing>.Failure(validation.Error!);

        return Result<Listing>.Success(new Listing
        {
            Id = Guid.NewGuid(),
            SellerId = sellerId,
            Title = title!.Trim(),
            Category = category,
            Condition = condition,
            AskingPrice = askingPrice,
            OriginalPrice = originalPrice,
            AgeInMonths = ageInMonths,
            Status = ListingStatus.Draft,
            Version = 1
        });
    }

    /// <summary>Edit allowed only while the listing is Draft or Active.</summary>
    public Result Update(
        string? title, Category category, Condition condition,
        Money askingPrice, Money originalPrice, int ageInMonths)
    {
        lock (_gate)
        {
            var editable = EnsureEditable();
            if (!editable.IsSuccess) return editable;

            var validation = Validate(title, category, condition, askingPrice, originalPrice, ageInMonths);
            if (!validation.IsSuccess) return validation;

            Title = title!.Trim();
            Category = category;
            Condition = condition;
            AskingPrice = askingPrice;
            OriginalPrice = originalPrice;
            AgeInMonths = ageInMonths;
            Touch();
            return Result.Success();
        }
    }

    /// <summary>A listing is editable (and deletable) while it is Draft or Active.</summary>
    public bool IsEditable => Status is ListingStatus.Draft or ListingStatus.Active;

    /// <summary>Shared state guard for Update and Delete.</summary>
    public Result EnsureEditable()
    {
        lock (_gate)
        {
            return IsEditable
                ? Result.Success()
                : Result.Failure(Error.Conflict("Listing.NotEditable", "A reserved or sold listing cannot be modified or deleted."));
        }
    }

    private static Result Validate(
        string? title, Category category, Condition condition,
        Money askingPrice, Money originalPrice, int ageInMonths)
    {
        var trimmed = title?.Trim();

        if (string.IsNullOrEmpty(trimmed) || trimmed.Length < MinTitleLength || trimmed.Length > MaxTitleLength)
            return Result.Failure(Error.Validation(
                $"Title must be between {MinTitleLength} and {MaxTitleLength} characters.", "Listing.TitleInvalid"));
        if (!Enum.IsDefined(category))
            return Result.Failure(Error.Validation("Category is invalid.", "Listing.CategoryInvalid"));
        if (!Enum.IsDefined(condition))
            return Result.Failure(Error.Validation("Condition is invalid.", "Listing.ConditionInvalid"));
        if (askingPrice.Amount <= 0)
            return Result.Failure(Error.Validation("Asking price must be greater than zero.", "Listing.AskingPriceInvalid"));
        if (originalPrice.Amount <= 0)
            return Result.Failure(Error.Validation("Original price must be greater than zero.", "Listing.OriginalPriceInvalid"));
        if (ageInMonths < 0 || ageInMonths > MaxAgeInMonths)
            return Result.Failure(Error.Validation(
                $"Age must be between 0 and {MaxAgeInMonths} months.", "Listing.AgeInvalid"));

        return Result.Success();
    }

    // R1
    public Result Publish()
    {
        lock (_gate)
        {
            if (Status != ListingStatus.Draft)
                return Result.Failure(Error.Validation("Only a draft listing can be published.", "Listing.NotDraft"));

            Status = ListingStatus.Active;
            Touch();
            return Result.Success();
        }
    }

    // Take a flyer down from the board without deleting it: Active -> Draft.
    // Only an Active listing: a reserved one is held by a buyer, a sold one is final.
    public Result Unpublish()
    {
        lock (_gate)
        {
            if (Status != ListingStatus.Active)
                return Result.Failure(Error.Validation("Only an active listing can be taken down.", "Listing.NotActive"));

            Status = ListingStatus.Draft;
            Touch();
            return Result.Success();
        }
    }

    // R2, R3, R4 (R5 lives in the handler; R6 in Reservation.IsActive)
    public Result<Reservation> Reserve(Guid buyerId, DateTimeOffset now)
    {
        lock (_gate)
        {
            if (Status == ListingStatus.Sold)
                return Result<Reservation>.Failure(Error.Conflict("Listing.Sold", "The listing has already been sold."));
            if (buyerId == SellerId)
                return Result<Reservation>.Failure(Error.Validation("You cannot reserve your own listing.", "Reservation.OwnListing"));
            if (Status != ListingStatus.Active)
                return Result<Reservation>.Failure(Error.Conflict("Listing.NotAvailable", "The listing is not available for reservation."));

            var reservation = Reservation.Create(Id, buyerId, now);
            _reservations.Add(reservation);
            Status = ListingStatus.Reserved;
            Touch();
            return Result<Reservation>.Success(reservation);
        }
    }

    // Used on cancel: Reserved -> Active. The reservation is passed in because EF Core
    // does not load the aggregate's private collection (see ListingConfiguration).
    public Result CancelReservation(Reservation reservation)
    {
        lock (_gate)
        {
            if (Status != ListingStatus.Reserved)
                return Result.Failure(Error.Conflict("Listing.NotReserved", "The listing is not reserved."));
            if (reservation.ListingId != Id)
                return Result.Failure(Error.Conflict("Reservation.NotActive", "The reservation does not belong to this listing."));

            var cancelled = reservation.Cancel();
            if (!cancelled.IsSuccess)
                return cancelled;

            Status = ListingStatus.Active;
            Touch();
            return Result.Success();
        }
    }

    // Used on lazy expiry: Reserved -> Active, but only once the hold is past ExpiresAt.
    public Result ExpireReservation(Reservation reservation, DateTimeOffset now)
    {
        lock (_gate)
        {
            if (Status != ListingStatus.Reserved)
                return Result.Failure(Error.Conflict("Listing.NotReserved", "The listing is not reserved."));
            if (reservation.ListingId != Id)
                return Result.Failure(Error.Conflict("Reservation.NotActive", "The reservation does not belong to this listing."));

            var expired = reservation.Expire(now);
            if (!expired.IsSuccess)
                return expired;

            Status = ListingStatus.Active;
            Touch();
            return Result.Success();
        }
    }

    // R7 (ownership check stays in the handler): Reserved -> Sold, and the active reservation is completed.
    public Result MarkSold(Reservation reservation, Money price)
    {
        lock (_gate)
        {
            if (Status != ListingStatus.Reserved)
                return Result.Failure(Error.Conflict("Listing.NotReserved", "Only a reserved listing can be sold."));
            if (price.Amount <= 0)
                return Result.Failure(Error.Validation("Sold price must be greater than zero.", "Listing.SoldPriceInvalid"));
            if (reservation.ListingId != Id)
                return Result.Failure(Error.Conflict("Reservation.NotActive", "The reservation does not belong to this listing."));

            var completed = reservation.Complete();
            if (!completed.IsSuccess)
                return completed;

            Status = ListingStatus.Sold;
            SoldPrice = price;
            Touch();
            return Result.Success();
        }
    }

    private void Touch() => Version++;
}
