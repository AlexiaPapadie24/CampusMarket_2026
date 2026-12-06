using System.Globalization;
using System.Text.Json;
using CampusMarket.Ml;
using Microsoft.ML;
using Microsoft.ML.Trainers.FastTree;
using Microsoft.ML.Transforms;

namespace CampusMarket.ModelTrainer;

/// <summary>
/// Trains the FastTree regression model, evaluates it on a held-out test set and writes both the
/// model artifact and the metrics consumed by the API.
/// </summary>
public static class ModelTrainer
{
    private const string ModelFileName = "price-model.zip";
    private const string MetadataFileName = "price-model.metrics.json";
    private const float TestFraction = 0.20f;
    private const int Seed = 42;

    private static readonly JsonSerializerOptions MetadataJsonOptions = new()
    {
        WriteIndented = true
    };

    public static int Run(string[] args)
    {
        var options = TrainerOptions.Parse(args);

        if (!File.Exists(options.DataPath))
        {
            Console.Error.WriteLine($"Training data not found: {options.DataPath}");
            Console.Error.WriteLine(TrainerOptions.Usage);
            return 1;
        }

        var mlContext = new MLContext(seed: Seed);
        var data = mlContext.Data.LoadFromTextFile<PriceModelInput>(
            options.DataPath,
            hasHeader: true,
            separatorChar: ',');

        var shuffled = mlContext.Data.ShuffleRows(data, seed: Seed);
        var split = mlContext.Data.TrainTestSplit(shuffled, testFraction: TestFraction, seed: Seed);

        var trainer = mlContext.Regression.Trainers.FastTree(new FastTreeRegressionTrainer.Options
        {
            LabelColumnName = nameof(PriceModelInput.SoldPrice),
            FeatureColumnName = "Features",
            NumberOfLeaves = 20,
            NumberOfTrees = 100,
            MinimumExampleCountPerLeaf = 10,
            LearningRate = 0.1
        });

        var pipeline = mlContext.Transforms.Categorical.OneHotEncoding(
                outputColumnName: "CategoryEncoded",
                inputColumnName: nameof(PriceModelInput.Category),
                outputKind: OneHotEncodingEstimator.OutputKind.Indicator)
            .Append(mlContext.Transforms.Categorical.OneHotEncoding(
                outputColumnName: "ConditionEncoded",
                inputColumnName: nameof(PriceModelInput.Condition),
                outputKind: OneHotEncodingEstimator.OutputKind.Indicator))
            .Append(mlContext.Transforms.Concatenate(
                "Features",
                "CategoryEncoded",
                "ConditionEncoded",
                nameof(PriceModelInput.AgeInMonths),
                nameof(PriceModelInput.ListPrice)))
            .Append(trainer);

        var model = pipeline.Fit(split.TrainSet);

        var trainRows = mlContext.Data
            .CreateEnumerable<PriceModelInput>(split.TrainSet, reuseRowObject: false)
            .ToList();
        var testRows = mlContext.Data
            .CreateEnumerable<PriceModelInput>(split.TestSet, reuseRowObject: false)
            .ToList();

        using var predictionEngine = mlContext.Model
            .CreatePredictionEngine<PriceModelInput, PriceModelOutput>(model);

        var modelPairs = testRows
            .Select(row => (
                Actual: (double)row.SoldPrice,
                Predicted: (double)predictionEngine.Predict(row).PredictedPrice))
            .ToList();

        var categoryAverages = trainRows
            .GroupBy(row => row.Category)
            .ToDictionary(
                group => group.Key,
                group => group.Average(row => (double)row.SoldPrice));
        var globalAverage = trainRows.Average(row => (double)row.SoldPrice);

        var baselinePairs = testRows
            .Select(row => (
                Actual: (double)row.SoldPrice,
                Predicted: categoryAverages.GetValueOrDefault(row.Category, globalAverage)))
            .ToList();

        var modelMetrics = Metrics.Calculate(modelPairs);
        var baselineMetrics = Metrics.Calculate(baselinePairs);
        var beatsBaseline = modelMetrics.Mae < baselineMetrics.Mae;

        Directory.CreateDirectory(options.OutputDirectory);
        var modelPath = Path.Combine(options.OutputDirectory, ModelFileName);
        var metadataPath = Path.Combine(options.OutputDirectory, MetadataFileName);

        mlContext.Model.Save(model, split.TrainSet.Schema, modelPath);

        var metadata = new PriceModelMetadata(
            TrainedAtUtc: DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            DataSource: Path.GetFileName(options.DataPath),
            Synthetic: Path.GetFileName(options.DataPath).Contains("synthetic", StringComparison.OrdinalIgnoreCase),
            TrainingRows: trainRows.Count,
            TestRows: testRows.Count,
            Mae: ToDecimal(modelMetrics.Mae),
            Rmse: ToDecimal(modelMetrics.Rmse),
            RSquared: ToDecimal(modelMetrics.RSquared),
            BaselineMae: ToDecimal(baselineMetrics.Mae),
            BaselineRmse: ToDecimal(baselineMetrics.Rmse),
            BaselineRSquared: ToDecimal(baselineMetrics.RSquared),
            BeatsBaseline: beatsBaseline);

        File.WriteAllText(metadataPath, JsonSerializer.Serialize(metadata, MetadataJsonOptions));

        Console.WriteLine("=== ML.NET price model ===");
        Console.WriteLine($"Data:             {options.DataPath}");
        Console.WriteLine($"Training rows:    {trainRows.Count}");
        Console.WriteLine($"Test rows:        {testRows.Count}");
        Console.WriteLine();
        Console.WriteLine("Metric          Model       Baseline (category average)");
        Console.WriteLine($"MAE             {modelMetrics.Mae,10:F2}  {baselineMetrics.Mae,10:F2}");
        Console.WriteLine($"RMSE            {modelMetrics.Rmse,10:F2}  {baselineMetrics.Rmse,10:F2}");
        Console.WriteLine($"R²              {modelMetrics.RSquared,10:F4}  {baselineMetrics.RSquared,10:F4}");
        Console.WriteLine();
        Console.WriteLine($"Model beats baseline: {(beatsBaseline ? "YES" : "NO")}");
        Console.WriteLine($"Saved model:      {modelPath}");
        Console.WriteLine($"Saved metrics:    {metadataPath}");

        return beatsBaseline ? 0 : 2;
    }

    private static decimal ToDecimal(double value) =>
        decimal.Round((decimal)value, 4, MidpointRounding.AwayFromZero);

    private sealed record Metrics(double Mae, double Rmse, double RSquared)
    {
        public static Metrics Calculate(IReadOnlyList<(double Actual, double Predicted)> pairs)
        {
            var mae = pairs.Average(pair => Math.Abs(pair.Actual - pair.Predicted));
            var mse = pairs.Average(pair => Math.Pow(pair.Actual - pair.Predicted, 2));
            var mean = pairs.Average(pair => pair.Actual);
            var totalVariance = pairs.Sum(pair => Math.Pow(pair.Actual - mean, 2));
            var residualVariance = pairs.Sum(pair => Math.Pow(pair.Actual - pair.Predicted, 2));
            var rSquared = totalVariance == 0
                ? residualVariance == 0 ? 1 : 0
                : 1 - residualVariance / totalVariance;

            return new Metrics(mae, Math.Sqrt(mse), rSquared);
        }
    }
}
