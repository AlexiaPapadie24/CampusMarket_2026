using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Listings.CreateListing;

public sealed class CreateListingHandler
{
    private readonly IListingRepository _listings;
    private readonly IMemberRepository _members;
    private readonly IUnitOfWork _unitOfWork;

    public CreateListingHandler(
        IListingRepository listings,
        IMemberRepository members,
        IUnitOfWork unitOfWork)
    {
        _listings = listings;
        _members = members;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Listing>> HandleAsync(CreateListingCommand command, CancellationToken cancellationToken = default)
    {
        var errors = CreateListingValidator.Validate(command);
        if (errors.Count > 0)
            return Result<Listing>.Failure(Error.Validation(string.Join(" ", errors)));

        // UC2 precondition — the seller must exist.
        var seller = await _members.GetByIdAsync(command.SellerId, cancellationToken);
        if (!seller.IsSuccess)
            return Result<Listing>.Failure(seller.Error!);

        var listing = Listing.CreateDraft(
            command.SellerId,
            command.Title,
            command.Category,
            command.Condition,
            command.AskingPrice,
            command.OriginalPrice,
            command.AgeInMonths);

        var added = await _listings.AddAsync(listing, cancellationToken);
        if (!added.IsSuccess)
            return Result<Listing>.Failure(added.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<Listing>.Failure(saved.Error!);

        return Result<Listing>.Success(listing);
    }
}
