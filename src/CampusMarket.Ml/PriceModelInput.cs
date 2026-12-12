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

    /// <summary>
    /// Derived feature: category and condition together. It lets the trees learn that, for example,
    /// a worn laptop and a worn textbook depreciate differently.
    /// </summary>
    public string CategoryCondition { get; set; } = string.Empty;

    /// <summary>Derived feature: log(1 + age). It reduces the long tail of very old items.</summary>
    public float LogAgeInMonths { get; set; }

    /// <summary>Derived feature: log(1 + list price). It handles the wide price range across categories.</summary>
    public float LogListPrice { get; set; }

    /// <summary>
    /// Label used for training: log(1 + <see cref="SoldPrice"/>). Prices are positive and skewed, so
    /// the model learns in log space and the API converts the score back with exp(score) - 1.
    /// </summary>
    public float LogSoldPrice { get; set; }

    /// <summary>
    /// Training weight. Real sold listings get a higher weight than bootstrap data when both are
    /// combined. It is ignored at prediction time.
    /// </summary>
    public float Weight { get; set; } = 1f;
}
