using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain.Offers;

namespace CampusMarket.Api.Features.Offers.GetMyOffers;

/// <summary>The offers the member made (as buyer) and received (as seller), newest first.</summary>
public sealed class GetMyOffersHandler : IQueryHandler<GetMyOffersQuery, IReadOnlyList<OfferResponse>>
{
    private readonly IOfferRepository _offers;

    public GetMyOffersHandler(IOfferRepository offers) => _offers = offers;

    public async Task<Result<IReadOnlyList<OfferResponse>>> HandleAsync(GetMyOffersQuery query, CancellationToken cancellationToken = default)
    {
        var offers = await _offers.GetByMemberIdAsync(query.MemberId, cancellationToken);
        IReadOnlyList<OfferResponse> result = offers.Select(OfferResponse.FromDomain).ToList();
        return Result<IReadOnlyList<OfferResponse>>.Success(result);
    }
}
