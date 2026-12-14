using CampusMarket.Ml;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using SQLitePCL;
using Xunit;

namespace CampusMarket.UnitTests.Ml;

public class RealSalesReaderTests
{
    [Fact]
    public void Given_DatabaseWithSoldAndOtherRows_When_Reading_Then_ReturnsOnlyValidSoldRows()
    {
        var path = CreateDatabase(connection =>
        {
            Insert(connection, "Laptops", "Good", 24, "3500.0", "2000.0", "Sold");
            Insert(connection, "Textbooks", "New", 0, "100.0", null, "Sold");
            Insert(connection, "Other", "Worn", 12, "100.0", "0", "Sold");
            Insert(connection, "Other", "Good", 12, "100.0", "50.0", "Active");
            Insert(connection, "Laptops", "Good", 36, "2000.0", "900.0", "Sold");
        });

        try
        {
            var rows = RealSalesReader.Read(path);

            rows.Should().HaveCount(2);
            rows[0].Category.Should().Be("Laptops");
            rows[0].Condition.Should().Be("Good");
            rows[0].AgeInMonths.Should().Be(24);
            rows[0].ListPrice.Should().Be(3500f);
            rows[0].SoldPrice.Should().Be(2000f);
            rows[1].SoldPrice.Should().Be(900f);
        }
        finally
        {
            // SQLite keeps pooled connections open; on Windows the file cannot be deleted until they are closed.
            SqliteConnection.ClearAllPools();
            File.Delete(path);
        }
    }

    [Fact]
    public void Given_MissingDatabase_When_Reading_Then_ThrowsFileNotFound()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");

        var action = () => RealSalesReader.Read(path);

        action.Should().Throw<FileNotFoundException>();
    }

    [Fact]
    public void Given_EmptyPath_When_Reading_Then_ThrowsArgumentException()
    {
        var action = () => RealSalesReader.Read(" ");

        action.Should().Throw<ArgumentException>();
    }

    private static string CreateDatabase(Action<SqliteConnection> seed)
    {
        Batteries_V2.Init();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");

        using var connection = new SqliteConnection($"Data Source={path}");
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText =
            """
            CREATE TABLE "Listings" (
              "Id" TEXT NOT NULL CONSTRAINT "PK_Listings" PRIMARY KEY,
              "SellerId" TEXT NOT NULL,
              "Title" TEXT NOT NULL,
              "Category" TEXT NOT NULL,
              "Condition" TEXT NOT NULL,
              "AskingPrice" TEXT NOT NULL,
              "OriginalPrice" TEXT NOT NULL,
              "AgeInMonths" INTEGER NOT NULL,
              "Status" TEXT NOT NULL,
              "SoldPrice" TEXT NULL,
              "Version" INTEGER NOT NULL
            )
            """;
        command.ExecuteNonQuery();

        seed(connection);
        return path;
    }

    private static void Insert(
        SqliteConnection connection,
        string category,
        string condition,
        int ageInMonths,
        string originalPrice,
        string? soldPrice,
        string status)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO "Listings"
                ("Id", "SellerId", "Title", "Category", "Condition", "AskingPrice",
                 "OriginalPrice", "AgeInMonths", "Status", "SoldPrice", "Version")
            VALUES
                ($id, $sellerId, 'Test row', $category, $condition, $originalPrice,
                 $originalPrice, $age, $status, $soldPrice, 1)
            """;
        command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
        command.Parameters.AddWithValue("$sellerId", Guid.NewGuid().ToString());
        command.Parameters.AddWithValue("$category", category);
        command.Parameters.AddWithValue("$condition", condition);
        command.Parameters.AddWithValue("$originalPrice", originalPrice);
        command.Parameters.AddWithValue("$age", ageInMonths);
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$soldPrice", (object?)soldPrice ?? DBNull.Value);
        command.ExecuteNonQuery();
    }
}
