namespace CampusMarket.Api.Features.Listings.SuggestPrice;

/// <summary>A price predicted by the ML.NET model and the RMSE measured when it was evaluated.</summary>
public sealed record PriceSuggestion(decimal SuggestedPrice, decimal Rmse);
