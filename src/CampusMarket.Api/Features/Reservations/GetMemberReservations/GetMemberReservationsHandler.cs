using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Domain.Reservations;

namespace CampusMarket.Api.Features.Reservations.GetMemberReservations;

public sealed class GetMemberReservationsHandler
{
    private readonly IMemberRepository _members;
    private readonly IReservationRepository _reservations;

    public GetMemberReservationsHandler(IMemberRepository members, IReservationRepository reservations)
    {
        _members = members;
        _reservations = reservations;
    }

    public async Task<Result<IReadOnlyList<Reservation>>> HandleAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        var member = await _members.GetByIdAsync(memberId, cancellationToken);
        if (!member.IsSuccess)
            return Result<IReadOnlyList<Reservation>>.Failure(member.Error!);

        var list = await _reservations.GetByBuyerIdAsync(memberId, cancellationToken);
        return Result<IReadOnlyList<Reservation>>.Success(list);
    }
}
