namespace CampusMarket.Api.Features.Listings.SuggestPrice;

/// <summary>
/// Advisory price suggestion. <see cref="Mode"/> is <c>model</c> when the ML.NET artifact answered
/// and <c>baseline</c> when the comparable/formula fallback is used. <see cref="Rmse"/> is the margin used
/// to build <see cref="Min"/>/<see cref="Max"/>; <see cref="SampleSize"/> is the number of local
/// comparable listings used by the fallback (sold first, otherwise active asking prices).
/// </summary>
public sealed record SuggestPriceResponse(
    decimal SuggestedPrice,
    decimal Min,
    decimal Max,
    decimal Rmse,
    string Mode,
    int SampleSize);
