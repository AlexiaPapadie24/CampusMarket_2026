using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>HTTP contract used by the price suggestion widget (T6).</summary>
public sealed class PriceSuggestionIntegrationTests
{
    [Fact]
    public async Task Given_NoComparableSales_When_RequestingPriceSuggestion_Then_ReturnsBaselineRange()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.PostAsJsonAsync(
            "/api/v1/listings/price-suggestion",
            new
            {
                category = "Laptops",
                condition = "Good",
                ageInMonths = 24,
                originalPrice = 3500m
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1463.00m, body.GetProperty("suggestedPrice").GetDecimal());
        Assert.Equal(1243.55m, body.GetProperty("min").GetDecimal());
        Assert.Equal(1682.45m, body.GetProperty("max").GetDecimal());
        Assert.Equal(219.45m, body.GetProperty("rmse").GetDecimal());
        Assert.Equal("baseline", body.GetProperty("mode").GetString());
        Assert.Equal(0, body.GetProperty("sampleSize").GetInt32());
    }

    [Fact]
    public async Task Given_InvalidOriginalPrice_When_RequestingPriceSuggestion_Then_ReturnsBadRequest()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.PostAsJsonAsync(
            "/api/v1/listings/price-suggestion",
            new
            {
                category = "Laptops",
                condition = "Good",
                ageInMonths = 24,
                originalPrice = 0m
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Validation.Invalid", body.GetProperty("code").GetString());
    }
}
