namespace CampusMarket.Ml;

/// <summary>
/// Builds the derived columns used by both the trainer and the API. Keeping this in one place
/// guarantees that a row seen at prediction time is prepared exactly like a training row.
/// </summary>
public static class PriceModelInputExtensions
{
    public static PriceModelInput WithDerivedFeatures(this PriceModelInput row, float weight = 1f)
    {
        row.CategoryCondition = $"{row.Category}|{row.Condition}";
        row.LogAgeInMonths = (float)Math.Log(1 + Math.Max(0, row.AgeInMonths));
        row.LogListPrice = (float)Math.Log(1 + Math.Max(0, row.ListPrice));
        row.LogSoldPrice = (float)Math.Log(1 + Math.Max(0, row.SoldPrice));
        row.Weight = weight;
        return row;
    }
}
