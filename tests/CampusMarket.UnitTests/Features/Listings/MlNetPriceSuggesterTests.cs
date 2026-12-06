using System.Text.Json;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Listings.SuggestPrice;
using CampusMarket.Ml;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Listings;

public class MlNetPriceSuggesterTests
{
    private const string ModelRelativePath = "Models/price-model.zip";
    private const string MetadataRelativePath = "Models/price-model.metrics.json";

    [Fact]
    public void Given_ModelFileIsMissing_When_CreatingSuggester_Then_ItFallsBackToBaseline()
    {
        using var sut = CreateSuggester(
            Path.GetTempPath(),
            Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.zip"),
            Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json"));

        sut.IsAvailable.Should().BeFalse();
        sut.Suggest(Category.Laptops, Condition.Good, 12, 1_000m).Should().BeNull();
    }

    [Fact]
    public void Given_InvalidModelFile_When_CreatingSuggester_Then_ItFallsBackToBaseline()
    {
        var invalidModel = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.zip");
        File.WriteAllText(invalidModel, "this is not an ML.NET model");

        try
        {
            using var sut = CreateSuggester(Path.GetTempPath(), invalidModel, invalidModel + ".json");

            sut.IsAvailable.Should().BeFalse();
            sut.Suggest(Category.Textbooks, Condition.New, 0, 100m).Should().BeNull();
        }
        finally
        {
            File.Delete(invalidModel);
        }
    }

    [Fact]
    public void Given_ValidModelAndMetadata_When_SuggestingPrice_Then_ReturnsPredictionAndTestRmse()
    {
        using var sut = CreateSuggester(AppContext.BaseDirectory, ModelRelativePath, MetadataRelativePath);

        sut.IsAvailable.Should().BeTrue();
        var suggestion = sut.Suggest(Category.Laptops, Condition.Good, 24, 3_500m);
        var metadata = JsonSerializer.Deserialize<PriceModelMetadata>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, MetadataRelativePath)));

        suggestion.Should().NotBeNull();
        suggestion!.SuggestedPrice.Should().BeGreaterThan(0m);
        suggestion.Rmse.Should().Be(metadata!.Rmse);
    }

    [Fact]
    public void Given_ValidModelWithoutMetadata_When_SuggestingPrice_Then_UsesTheFallbackErrorRatio()
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);
        File.Copy(Path.Combine(AppContext.BaseDirectory, ModelRelativePath), Path.Combine(tempDirectory, "price-model.zip"));

        try
        {
            using var sut = CreateSuggester(tempDirectory, "price-model.zip", "missing.metrics.json");

            var suggestion = sut.Suggest(Category.Laptops, Condition.Good, 24, 3_500m);

            suggestion.Should().NotBeNull();
            suggestion!.Rmse.Should().Be(suggestion.SuggestedPrice * 0.15m);
        }
        finally
        {
            Directory.Delete(tempDirectory, recursive: true);
        }
    }

    [Fact]
    public void Given_ValidModelWithInvalidMetadata_When_SuggestingPrice_Then_UsesTheFallbackErrorRatio()
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);
        File.Copy(Path.Combine(AppContext.BaseDirectory, ModelRelativePath), Path.Combine(tempDirectory, "price-model.zip"));
        File.WriteAllText(Path.Combine(tempDirectory, "price-model.metrics.json"), "{ not valid json");

        try
        {
            using var sut = CreateSuggester(tempDirectory, "price-model.zip", "price-model.metrics.json");

            var suggestion = sut.Suggest(Category.Laptops, Condition.Good, 24, 3_500m);

            suggestion.Should().NotBeNull();
            suggestion!.Rmse.Should().Be(suggestion.SuggestedPrice * 0.15m);
        }
        finally
        {
            Directory.Delete(tempDirectory, recursive: true);
        }
    }

    private static MlNetPriceSuggester CreateSuggester(string contentRoot, string modelPath, string metadataPath)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PriceModel:ModelPath"] = modelPath,
                ["PriceModel:MetadataPath"] = metadataPath
            })
            .Build();

        return new MlNetPriceSuggester(
            new FakeHostEnvironment(contentRoot),
            configuration,
            NullLogger<MlNetPriceSuggester>.Instance);
    }

    private sealed class FakeHostEnvironment(string contentRootPath) : IHostEnvironment
    {
        public string ApplicationName { get; set; } = "CampusMarket.UnitTests";
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ContentRootPath { get; set; } = contentRootPath;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
