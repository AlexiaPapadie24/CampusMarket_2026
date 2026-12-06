namespace CampusMarket.Ml;

/// <summary>
/// Metrics stored next to <c>price-model.zip</c>. The API uses <see cref="Rmse"/> to build the
/// suggested range and exposes the rest for evaluation and documentation.
/// </summary>
public sealed record PriceModelMetadata(
    string TrainedAtUtc,
    string DataSource,
    bool Synthetic,
    int TrainingRows,
    int TestRows,
    decimal Mae,
    decimal Rmse,
    decimal RSquared,
    decimal BaselineMae,
    decimal BaselineRmse,
    decimal BaselineRSquared,
    bool BeatsBaseline);
