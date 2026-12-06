using Microsoft.ML.Data;

namespace CampusMarket.Ml;

/// <summary>
/// One training row for the price model. The same shape is used at prediction time; the
/// <see cref="SoldPrice"/> label is simply left at its default value when only a suggestion is needed.
/// </summary>
public sealed class PriceModelInput
{
    [LoadColumn(0)]
    public string Category { get; set; } = string.Empty;

    [LoadColumn(1)]
    public string Condition { get; set; } = string.Empty;

    [LoadColumn(2)]
    public float AgeInMonths { get; set; }

    [LoadColumn(3)]
    public float ListPrice { get; set; }

    [LoadColumn(4)]
    public float SoldPrice { get; set; }
}
