namespace CampusMarket.Api.Common;

/// <summary>
/// Single source of truth for the public API prefix and version.
/// Every exposed route lives under <see cref="Prefix"/>, for example
/// <c>/api/v1/listings</c>.
/// </summary>
public static class ApiRoutes
{
    public const string Version = "v1";

    public const string Prefix = "/api/" + Version;

    /// <summary>Builds an absolute route inside the versioned API.</summary>
    public static string For(string path) => $"{Prefix}{path}";
}
