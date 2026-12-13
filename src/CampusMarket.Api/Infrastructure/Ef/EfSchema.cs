namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>Table names shared by the entity configurations and the constraint-error mapper.</summary>
internal static class EfSchema
{
    public const string ListingsTable = "Listings";
    public const string MembersTable = "Members";
    public const string ReservationsTable = "Reservations";
    public const string MessagesTable = "Messages";
    public const string OffersTable = "Offers";

    public const string MemberEmailIndex = "IX_Members_Email";
}
