namespace CampusMarket.ModelTrainer;

public sealed record TrainerOptions(
    string? DataPath,
    string? DatabasePath,
    string OutputDirectory,
    int MinRealSales,
    float RealSalesWeight)
{
    public const string DefaultDataPath = "data/synthetic-sales.csv";
    public const string DefaultOutputDirectory = "src/CampusMarket.Api/Models";
    public const int DefaultMinRealSales = 20;
    public const float DefaultRealSalesWeight = 5f;

    public static TrainerOptions Parse(string[] args)
    {
        string? dataPath = null;
        string? databasePath = null;
        var outputDirectory = DefaultOutputDirectory;
        var minRealSales = DefaultMinRealSales;
        var realSalesWeight = DefaultRealSalesWeight;

        for (var index = 0; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--data":
                    dataPath = NextValue(args, ref index, "--data");
                    break;
                case "--db":
                    databasePath = NextValue(args, ref index, "--db");
                    break;
                case "--output":
                    outputDirectory = NextValue(args, ref index, "--output");
                    break;
                case "--min-real-sales":
                    minRealSales = NextInt(args, ref index, "--min-real-sales");
                    break;
                case "--real-weight":
                    realSalesWeight = NextFloat(args, ref index, "--real-weight");
                    break;
                case "-h":
                case "--help":
                    throw new ArgumentException(Usage);
                default:
                    throw new ArgumentException($"Unknown argument '{args[index]}'.\n\n{Usage}");
            }
        }

        if (minRealSales < 1)
            throw new ArgumentException($"--min-real-sales must be at least 1.\n\n{Usage}");
        if (realSalesWeight <= 0)
            throw new ArgumentException($"--real-weight must be greater than zero.\n\n{Usage}");

        // Without --db the trainer keeps the original synthetic cold-start behaviour. With --db,
        // --data is optional and is only used as bootstrap data.
        dataPath ??= databasePath is null ? DefaultDataPath : null;

        return new TrainerOptions(dataPath, databasePath, outputDirectory, minRealSales, realSalesWeight);
    }

    public const string Usage =
        """
        Usage:
          dotnet run --project tools/CampusMarket.ModelTrainer -- [options]

        Recommended (real sales from the API database):
          --db src/CampusMarket.Api/campusmarket.db

        Options:
          --db <sqlite>          Train on Listings rows with Status = Sold.
          --data <csv>           CSV with Category,Condition,AgeInMonths,ListPrice,SoldPrice.
                                 Without --db it defaults to data/synthetic-sales.csv.
                                 With --db it is used as bootstrap data (cold start only).
          --output <dir>         Directory for price-model.zip and price-model.metrics.json
                                 (default: src/CampusMarket.Api/Models)
          --min-real-sales <n>   Minimum real rows when --db is used without --data (default: 20)
          --real-weight <n>      Weight of each real row when --data is also used (default: 5)
          -h, --help             Show this help
        """;

    private static string NextValue(string[] args, ref int index, string option)
    {
        if (index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]))
            throw new ArgumentException($"Option '{option}' needs a value.\n\n{Usage}");

        return args[++index];
    }

    private static int NextInt(string[] args, ref int index, string option)
    {
        var value = NextValue(args, ref index, option);
        return int.TryParse(value, out var parsed)
            ? parsed
            : throw new ArgumentException($"Option '{option}' needs an integer.\n\n{Usage}");
    }

    private static float NextFloat(string[] args, ref int index, string option)
    {
        var value = NextValue(args, ref index, option);
        return float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : throw new ArgumentException($"Option '{option}' needs a number.\n\n{Usage}");
    }
}
