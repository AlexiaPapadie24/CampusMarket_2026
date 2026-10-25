using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Domain.ValueObjects;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Listings.CreateListing;

public sealed class CreateListingHandler : ICommandHandler<CreateListingCommand, CreateListingResponse>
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

    public async Task<Result<CreateListingResponse>> HandleAsync(CreateListingCommand command, CancellationToken cancellationToken = default)
    {
        var errors = CreateListingValidator.Validate(command);
        if (errors.Count > 0)
            return Result<CreateListingResponse>.Failure(Error.Validation(string.Join(" ", errors)));

        // UC2 precondition — the seller must exist.
        var seller = await _members.GetByIdAsync(command.SellerId, cancellationToken);
        if (!seller.IsSuccess)
            return Result<CreateListingResponse>.Failure(seller.Error!);

        var askingPrice = Money.Create(command.AskingPrice);
        if (!askingPrice.IsSuccess)
            return Result<CreateListingResponse>.Failure(askingPrice.Error!);

        var originalPrice = Money.Create(command.OriginalPrice);
        if (!originalPrice.IsSuccess)
            return Result<CreateListingResponse>.Failure(originalPrice.Error!);

        var created = Listing.CreateDraft(
            command.SellerId,
            command.Title,
            command.Category,
            command.Condition,
            askingPrice.Value,
            originalPrice.Value,
            command.AgeInMonths);
        if (!created.IsSuccess)
            return Result<CreateListingResponse>.Failure(created.Error!);

        var listing = created.Value;

        var added = await _listings.AddAsync(listing, cancellationToken);
        if (!added.IsSuccess)
            return Result<CreateListingResponse>.Failure(added.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<CreateListingResponse>.Failure(saved.Error!);

        return Result<CreateListingResponse>.Success(CreateListingResponse.FromDomain(listing));
    }
}
