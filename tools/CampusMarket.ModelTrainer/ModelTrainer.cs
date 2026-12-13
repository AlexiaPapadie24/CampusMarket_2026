using System.Globalization;
using System.Text.Json;
using CampusMarket.Ml;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers.FastTree;
using Microsoft.ML.Transforms;

namespace CampusMarket.ModelTrainer;

/// <summary>
/// Trains the FastTree regression model from real sold listings (or a bootstrap CSV), selects the
/// best hyper-parameters on a validation split, evaluates on a held-out test set and writes both
/// the model artifact and the metrics consumed by the API.
/// </summary>
public static class ModelTrainer
{
    private const string ModelFileName = "price-model.zip";
    private const string MetadataFileName = "price-model.metrics.json";
    private const float TestFraction = 0.20f;
    private const float ValidationFraction = 0.20f;
    private const int Seed = 42;
    private const int MinimumRows = 20;

    private static readonly JsonSerializerOptions MetadataJsonOptions = new()
    {
        WriteIndented = true
    };

    private static readonly Candidate[] Candidates =
    [
        new(Leaves: 20, Trees: 100, LearningRate: 0.10, MinExamples: 10, UseCategoryCondition: false),
        new(Leaves: 20, Trees: 300, LearningRate: 0.05, MinExamples: 10, UseCategoryCondition: true),
        new(Leaves: 16, Trees: 150, LearningRate: 0.10, MinExamples: 10, UseCategoryCondition: true),
        new(Leaves: 40, Trees: 200, LearningRate: 0.05, MinExamples: 10, UseCategoryCondition: true),
        new(Leaves: 40, Trees: 300, LearningRate: 0.10, MinExamples: 10, UseCategoryCondition: true),
        new(Leaves: 64, Trees: 400, LearningRate: 0.05, MinExamples: 10, UseCategoryCondition: true),
        new(Leaves: 20, Trees: 200, LearningRate: 0.10, MinExamples: 20, UseCategoryCondition: true)
    ];

    public static int Run(string[] args)
    {
        var options = TrainerOptions.Parse(args);
        var mlContext = new MLContext(seed: Seed);

        var realRows = options.DatabasePath is null
            ? []
            : RealSalesReader.Read(options.DatabasePath).ToList();
        var bootstrapRows = options.DataPath is null
            ? []
            : LoadCsv(mlContext, options.DataPath);

        if (options.DatabasePath is not null && realRows.Count < options.MinRealSales && bootstrapRows.Count == 0)
        {
            Console.Error.WriteLine(
                $"Only {realRows.Count} real sold rows found in {options.DatabasePath}; " +
                $"at least {options.MinRealSales} are required. Add --data <bootstrap.csv> for a cold start.");
            return 3;
        }

        if (realRows.Count == 0 && bootstrapRows.Count == 0)
        {
            Console.Error.WriteLine("No training rows found. Point --db at a database with sold listings or provide --data.");
            return 3;
        }

        if (options.DatabasePath is not null && realRows.Count < options.MinRealSales)
        {
            Console.WriteLine(
                $"Warning: only {realRows.Count} real sold rows; using the bootstrap CSV as well " +
                $"(real rows have weight {options.RealSalesWeight:0.##}).");
        }

        var rows = new List<PriceModelInput>(realRows.Count + bootstrapRows.Count);
        var realWeight = bootstrapRows.Count > 0 ? options.RealSalesWeight : 1f;
        rows.AddRange(realRows.Select(row => row.WithDerivedFeatures(realWeight)));
        rows.AddRange(bootstrapRows.Select(row => row.WithDerivedFeatures(1f)));

        if (rows.Count < MinimumRows)
        {
            Console.Error.WriteLine($"At least {MinimumRows} training rows are required; got {rows.Count}.");
            return 3;
        }

        var data = mlContext.Data.LoadFromEnumerable(rows);
        var shuffled = mlContext.Data.ShuffleRows(data, seed: Seed);
        var split = mlContext.Data.TrainTestSplit(shuffled, testFraction: TestFraction, seed: Seed);
        var trainRows = ToList(mlContext, split.TrainSet);
        var testRows = ToList(mlContext, split.TestSet);

        var validationSplit = mlContext.Data.TrainTestSplit(
            split.TrainSet,
            testFraction: ValidationFraction,
            seed: Seed + 1);

        var bestCandidate = Candidates[0];
        var bestValidationMae = double.MaxValue;

        Console.WriteLine("=== Hyper-parameter selection (validation split) ===");
        foreach (var candidate in Candidates)
        {
            var validationModel = BuildPipeline(mlContext, candidate).Fit(validationSplit.TrainSet);
            var validationMetrics = Evaluate(mlContext, validationModel, validationSplit.TestSet);
            Console.WriteLine($"  {candidate} -> MAE {validationMetrics.Mae,8:F2}");

            if (validationMetrics.Mae < bestValidationMae)
            {
                bestValidationMae = validationMetrics.Mae;
                bestCandidate = candidate;
            }
        }

        var model = BuildPipeline(mlContext, bestCandidate).Fit(split.TrainSet);
        var modelMetrics = Evaluate(mlContext, model, split.TestSet);
        var baselineMetrics = EvaluateBaseline(trainRows, testRows);
        var beatsBaseline = modelMetrics.Mae < baselineMetrics.Mae;

        Directory.CreateDirectory(options.OutputDirectory);
        var modelPath = Path.Combine(options.OutputDirectory, ModelFileName);
        var metadataPath = Path.Combine(options.OutputDirectory, MetadataFileName);

        mlContext.Model.Save(model, split.TrainSet.Schema, modelPath);

        var dataSource = options.DatabasePath is not null
            ? options.DataPath is null
                ? options.DatabasePath
                : $"{options.DatabasePath} + {options.DataPath}"
            : options.DataPath!;

        var metadata = new PriceModelMetadata(
            TrainedAtUtc: DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            DataSource: dataSource,
            Synthetic: bootstrapRows.Count > 0 ||
                       (options.DatabasePath is null && IsSyntheticPath(options.DataPath)),
            TrainingRows: trainRows.Count,
            TestRows: testRows.Count,
            Mae: ToDecimal(modelMetrics.Mae),
            Rmse: ToDecimal(modelMetrics.Rmse),
            RSquared: ToDecimal(modelMetrics.RSquared),
            BaselineMae: ToDecimal(baselineMetrics.Mae),
            BaselineRmse: ToDecimal(baselineMetrics.Rmse),
            BaselineRSquared: ToDecimal(baselineMetrics.RSquared),
            BeatsBaseline: beatsBaseline,
            TargetTransform: PriceModelMetadata.LogTarget,
            RealSalesRows: realRows.Count,
            BootstrapRows: bootstrapRows.Count,
            BestParameters: bestCandidate.ToString(),
            ValidationMae: ToDecimal(bestValidationMae));

        File.WriteAllText(metadataPath, JsonSerializer.Serialize(metadata, MetadataJsonOptions));

        Console.WriteLine();
        Console.WriteLine("=== ML.NET price model ===");
        Console.WriteLine($"Real sales rows:  {realRows.Count} ({options.DatabasePath ?? "none"})");
        Console.WriteLine($"Bootstrap rows:   {bootstrapRows.Count} ({options.DataPath ?? "none"})");
        Console.WriteLine($"Training rows:    {trainRows.Count}");
        Console.WriteLine($"Test rows:        {testRows.Count}");
        Console.WriteLine($"Target:           log1p(SoldPrice)");
        Console.WriteLine($"Best parameters:  {bestCandidate}");
        Console.WriteLine($"Validation MAE:   {bestValidationMae:F2}");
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

    private static List<PriceModelInput> LoadCsv(MLContext mlContext, string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Training data not found: {path}", path);

        var data = mlContext.Data.LoadFromTextFile<CsvPriceRow>(
            path,
            hasHeader: true,
            separatorChar: ',');

        return mlContext.Data
            .CreateEnumerable<CsvPriceRow>(data, reuseRowObject: false)
            .Select(row => new PriceModelInput
            {
                Category = row.Category.Trim(),
                Condition = row.Condition.Trim(),
                AgeInMonths = row.AgeInMonths,
                ListPrice = row.ListPrice,
                SoldPrice = row.SoldPrice
            })
            .Where(row => !string.IsNullOrEmpty(row.Category) &&
                          !string.IsNullOrEmpty(row.Condition) &&
                          row.AgeInMonths >= 0 &&
                          row.ListPrice > 0 &&
                          row.SoldPrice > 0)
            .ToList();
    }

        private static EstimatorChain<RegressionPredictionTransformer<FastTreeRegressionModelParameters>> BuildPipeline(
        MLContext mlContext, Candidate candidate)
    {
        IEstimator<ITransformer> pipeline = mlContext.Transforms.Categorical.OneHotEncoding(
                outputColumnName: "CategoryEncoded",
                inputColumnName: nameof(PriceModelInput.Category),
                outputKind: OneHotEncodingEstimator.OutputKind.Indicator)
            .Append(mlContext.Transforms.Categorical.OneHotEncoding(
                outputColumnName: "ConditionEncoded",
                inputColumnName: nameof(PriceModelInput.Condition),
                outputKind: OneHotEncodingEstimator.OutputKind.Indicator));

        var featureColumns = new List<string> { "CategoryEncoded", "ConditionEncoded" };

        if (candidate.UseCategoryCondition)
        {
            pipeline = pipeline.Append(mlContext.Transforms.Categorical.OneHotEncoding(
                outputColumnName: "CategoryConditionEncoded",
                inputColumnName: nameof(PriceModelInput.CategoryCondition),
                outputKind: OneHotEncodingEstimator.OutputKind.Indicator));
            featureColumns.Add("CategoryConditionEncoded");
        }

        featureColumns.AddRange(
        [
            nameof(PriceModelInput.AgeInMonths),
            nameof(PriceModelInput.LogAgeInMonths),
            nameof(PriceModelInput.ListPrice),
            nameof(PriceModelInput.LogListPrice)
        ]);

        pipeline = pipeline.Append(mlContext.Transforms.Concatenate("Features", featureColumns.ToArray()));

        var trainer = mlContext.Regression.Trainers.FastTree(new FastTreeRegressionTrainer.Options
        {
            LabelColumnName = nameof(PriceModelInput.LogSoldPrice),
            FeatureColumnName = "Features",
            ExampleWeightColumnName = nameof(PriceModelInput.Weight),
            NumberOfLeaves = candidate.Leaves,
            NumberOfTrees = candidate.Trees,
            MinimumExampleCountPerLeaf = candidate.MinExamples,
            LearningRate = candidate.LearningRate
        });

        return pipeline.Append(trainer);
    }

    private static Metrics Evaluate(MLContext mlContext, ITransformer model, IDataView data)
    {
        using var predictionEngine = mlContext.Model
            .CreatePredictionEngine<PriceModelInput, PriceModelOutput>(model);

        var pairs = mlContext.Data
            .CreateEnumerable<PriceModelInput>(data, reuseRowObject: false)
            .Select(row =>
            {
                var logPrice = predictionEngine.Predict(row).PredictedLogPrice;
                var predicted = double.IsFinite(logPrice)
                    ? Math.Max(0d, Math.Exp(logPrice) - 1d)
                    : 0d;
                return ((double)row.SoldPrice, predicted);
            })
            .ToList();

        return Metrics.Calculate(pairs);
    }

    private static Metrics EvaluateBaseline(
        IReadOnlyList<PriceModelInput> trainRows,
        IReadOnlyList<PriceModelInput> testRows)
    {
        var categoryAverages = trainRows
            .GroupBy(row => row.Category)
            .ToDictionary(
                group => group.Key,
                group => group.Average(row => (double)row.SoldPrice));
        var globalAverage = trainRows.Average(row => (double)row.SoldPrice);

        var pairs = testRows
            .Select(row => (
                Actual: (double)row.SoldPrice,
                Predicted: categoryAverages.GetValueOrDefault(row.Category, globalAverage)))
            .ToList();

        return Metrics.Calculate(pairs);
    }

    private static List<PriceModelInput> ToList(MLContext mlContext, IDataView data) =>
        mlContext.Data.CreateEnumerable<PriceModelInput>(data, reuseRowObject: false).ToList();

    private static bool IsSyntheticPath(string? path) =>
        path is not null &&
        Path.GetFileName(path).Contains("synthetic", StringComparison.OrdinalIgnoreCase);

    private static decimal ToDecimal(double value) =>
        decimal.Round((decimal)value, 4, MidpointRounding.AwayFromZero);

    private sealed record Candidate(
        int Leaves,
        int Trees,
        double LearningRate,
        int MinExamples,
        bool UseCategoryCondition)
    {
        public override string ToString() =>
            FormattableString.Invariant(
                $"leaves={Leaves}, trees={Trees}, lr={LearningRate:0.###}, min={MinExamples}, category+condition={(UseCategoryCondition ? "yes" : "no")}");
    }

    private sealed class CsvPriceRow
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
