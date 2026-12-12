using Microsoft.ML.Data;

namespace CampusMarket.Ml;

/// <summary>
/// The regression score produced by the trained model. The model is trained on
/// log(1 + sold price), so callers must convert this value back with exp(score) - 1.
/// </summary>
public sealed class PriceModelOutput
{
    [ColumnName("Score")]
    public float PredictedLogPrice { get; set; }
}
