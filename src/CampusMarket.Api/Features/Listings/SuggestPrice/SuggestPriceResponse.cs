namespace CampusMarket.Api.Features.Listings.SuggestPrice;

/// <summary>
/// Advisory price suggestion. <see cref="Mode"/> is <c>baseline</c> while the ML model is
/// unavailable, and <see cref="Rmse"/> is the margin used to build <see cref="Min"/>/<see cref="Max"/>.
/// </summary>
public sealed record SuggestPriceResponse(
    decimal SuggestedPrice,
    decimal Min,
    decimal Max,
    decimal Rmse,
    string Mode,
    int SampleSize);
