using Microsoft.ML.Data;

namespace CampusMarket.Ml;

/// <summary>The regression score produced by the trained model.</summary>
public sealed class PriceModelOutput
{
    [ColumnName("Score")]
    public float PredictedPrice { get; set; }
}
