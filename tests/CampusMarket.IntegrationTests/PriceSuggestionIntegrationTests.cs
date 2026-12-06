using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>HTTP contract used by the price suggestion widget (T6).</summary>
public sealed class PriceSuggestionIntegrationTests
{
    [Fact]
    public async Task Given_NoLocalSales_When_RequestingPriceSuggestion_Then_ReturnsModelRange()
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
        var suggestedPrice = body.GetProperty("suggestedPrice").GetDecimal();
        var min = body.GetProperty("min").GetDecimal();
        var max = body.GetProperty("max").GetDecimal();
        var rmse = body.GetProperty("rmse").GetDecimal();

        Assert.Equal("model", body.GetProperty("mode").GetString());
        Assert.Equal(0, body.GetProperty("sampleSize").GetInt32());
        Assert.True(rmse > 0);
        Assert.True(min <= suggestedPrice);
        Assert.True(suggestedPrice <= max);
        Assert.True(max <= 1_000_000m);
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
