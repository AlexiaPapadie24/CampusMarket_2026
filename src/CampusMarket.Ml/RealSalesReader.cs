using System.Globalization;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace CampusMarket.Ml;

/// <summary>
/// Reads the real sales history directly from the SQLite database used by the API. A real sale is a
/// <c>Listings</c> row with <c>Status = 'Sold'</c> and a non-null, positive <c>SoldPrice</c>.
/// Invalid or incomplete rows are skipped instead of stopping the whole training run.
/// </summary>
public static class RealSalesReader
{
    static RealSalesReader()
    {
        Batteries_V2.Init();
    }

    public static IReadOnlyList<PriceModelInput> Read(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
            throw new ArgumentException("A SQLite database path is required.", nameof(databasePath));

        if (!File.Exists(databasePath))
            throw new FileNotFoundException($"SQLite database not found: {databasePath}", databasePath);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Category, Condition, AgeInMonths, OriginalPrice, SoldPrice
              FROM Listings
             WHERE Status = 'Sold'
               AND SoldPrice IS NOT NULL
            """;

        using var reader = command.ExecuteReader();
        var rows = new List<PriceModelInput>();

        while (reader.Read())
        {
            var category = reader.IsDBNull(0) ? null : reader.GetString(0).Trim();
            var condition = reader.IsDBNull(1) ? null : reader.GetString(1).Trim();
            var age = ReadInt(reader.GetValue(2));
            var listPrice = ReadMoney(reader.GetValue(3));
            var soldPrice = ReadMoney(reader.GetValue(4));

            if (string.IsNullOrEmpty(category) || string.IsNullOrEmpty(condition))
                continue;
            if (age is null or < 0 || listPrice is null or <= 0m || soldPrice is null or <= 0m)
                continue;

            rows.Add(new PriceModelInput
            {
                Category = category,
                Condition = condition,
                AgeInMonths = age.Value,
                ListPrice = (float)listPrice.Value,
                SoldPrice = (float)soldPrice.Value
            });
        }

        return rows;
    }

    private static int? ReadInt(object value) => value switch
    {
        int number => number,
        long number => checked((int)number),
        double number => checked((int)number),
        decimal number => checked((int)number),
        string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) => number,
        _ => null
    };

    private static decimal? ReadMoney(object value) => value switch
    {
        decimal number => number,
        double number => (decimal)number,
        float number => (decimal)number,
        long number => number,
        int number => number,
        string text when decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) => number,
        _ => null
    };
}
