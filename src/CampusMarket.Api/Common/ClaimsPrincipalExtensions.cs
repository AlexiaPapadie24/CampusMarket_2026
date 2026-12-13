using System.Security.Claims;

namespace CampusMarket.Api.Common;

public static class ClaimsPrincipalExtensions
{
    public static bool TryGetMemberId(this ClaimsPrincipal principal, out Guid memberId)
        => Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out memberId);
}
