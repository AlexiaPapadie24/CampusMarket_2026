using System.Text.Json;
using CampusMarket.Api.Domain;
using CampusMarket.Ml;
using Microsoft.Extensions.Logging;
using Microsoft.ML;

namespace CampusMarket.Api.Features.Listings.SuggestPrice;

/// <summary>
/// Loads the FastTree model produced by tools/CampusMarket.ModelTrainer at API startup. If the
/// artifact is missing or invalid, the suggester returns <c>null</c> and the API falls back to the
/// comparable/formula fallback instead of failing.
/// </summary>
public sealed class MlNetPriceSuggester : IPriceSuggester, IDisposable
{
    private const decimal MaxPrice = 1_000_000m;
    private const decimal DefaultErrorRatio = 0.15m;

    private static readonly Action<ILogger, string, decimal?, bool?, Exception?> LogModelLoaded =
        LoggerMessage.Define<string, decimal?, bool?>(
            LogLevel.Information,
            new EventId(1, "PriceModelLoaded"),
            "Loaded ML.NET price model from {ModelPath} (test RMSE: {Rmse}, synthetic data: {Synthetic}).");

    private readonly object _gate = new();
    private readonly PredictionEngine<PriceModelInput, PriceModelOutput>? _predictionEngine;
    private readonly PriceModelMetadata? _metadata;

    public MlNetPriceSuggester(
        IHostEnvironment environment,
        IConfiguration configuration,
        ILogger<MlNetPriceSuggester> logger)
    {
        var modelPath = ResolvePath(
            environment.ContentRootPath,
            configuration["PriceModel:ModelPath"] ?? "Models/price-model.zip");
        if (modelPath is null)
        {
            logger.LogWarning("ML.NET price model not found; the API will use the fallback.");
            return;
        }

        var metadataPath = ResolvePath(
            environment.ContentRootPath,
            configuration["PriceModel:MetadataPath"] ?? "Models/price-model.metrics.json");

        try
        {
            var mlContext = new MLContext(seed: 42);
            var model = mlContext.Model.Load(modelPath, out _);
            _predictionEngine = mlContext.Model.CreatePredictionEngine<PriceModelInput, PriceModelOutput>(model);
            _metadata = LoadMetadata(metadataPath);

            LogModelLoaded(logger, modelPath, _metadata?.Rmse, _metadata?.Synthetic, null);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "ML.NET price model at {ModelPath} could not be loaded; using baseline.", modelPath);
        }
    }

    public bool IsAvailable => _predictionEngine is not null;

    public PriceSuggestion? Suggest(Category category, Condition condition, int ageInMonths, decimal listPrice)
    {
        if (_predictionEngine is null)
            return null;

        var input = new PriceModelInput
        {
            Category = category.ToString(),
            Condition = condition.ToString(),
            AgeInMonths = ageInMonths,
            ListPrice = (float)Math.Clamp(listPrice, 0m, MaxPrice)
        }.WithDerivedFeatures();

        PriceModelOutput output;
        lock (_gate)
            output = _predictionEngine.Predict(input);

        // New artifacts learn log(1 + sold price); older/raw artifacts are still supported.
        var predictedPrice = string.Equals(
            _metadata?.TargetTransform,
            PriceModelMetadata.RawTarget,
            StringComparison.OrdinalIgnoreCase)
            ? output.PredictedLogPrice
            : (float)(Math.Exp(output.PredictedLogPrice) - 1d);
        if (!float.IsFinite(predictedPrice))
            return null;

        var suggestedPrice = Math.Clamp((decimal)predictedPrice, 0m, MaxPrice);
        var rmse = Math.Clamp(_metadata?.Rmse ?? suggestedPrice * DefaultErrorRatio, 1m, MaxPrice);
        return new PriceSuggestion(suggestedPrice, rmse);
    }

    public void Dispose() => _predictionEngine?.Dispose();

    private static string? ResolvePath(string contentRoot, string configuredPath)
    {
        if (Path.IsPathRooted(configuredPath))
            return File.Exists(configuredPath) ? configuredPath : null;

        var candidates = new[]
        {
            Path.Combine(contentRoot, configuredPath),
            Path.Combine(AppContext.BaseDirectory, configuredPath),
            Path.Combine(Directory.GetCurrentDirectory(), configuredPath)
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    private static PriceModelMetadata? LoadMetadata(string? path)
    {
        if (path is null || !File.Exists(path))
            return null;

        try
        {
            return JsonSerializer.Deserialize<PriceModelMetadata>(File.ReadAllText(path));
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
