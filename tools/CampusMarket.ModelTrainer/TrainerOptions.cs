namespace CampusMarket.ModelTrainer;

public sealed record TrainerOptions(string DataPath, string OutputDirectory)
{
    public const string DefaultDataPath = "data/synthetic-sales.csv";
    public const string DefaultOutputDirectory = "src/CampusMarket.Api/Models";

    public static TrainerOptions Parse(string[] args)
    {
        var dataPath = DefaultDataPath;
        var outputDirectory = DefaultOutputDirectory;

        for (var index = 0; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--data":
                    dataPath = NextValue(args, ref index, "--data");
                    break;
                case "--output":
                    outputDirectory = NextValue(args, ref index, "--output");
                    break;
                case "-h":
                case "--help":
                    throw new ArgumentException(Usage);
                default:
                    throw new ArgumentException($"Unknown argument '{args[index]}'.\n\n{Usage}");
            }
        }

        return new TrainerOptions(dataPath, outputDirectory);
    }

    public const string Usage =
        """
        Usage:
          dotnet run --project tools/CampusMarket.ModelTrainer -- [options]

        Options:
          --data <csv>       Training CSV (default: data/synthetic-sales.csv)
          --output <dir>     Directory for price-model.zip and price-model.metrics.json
                             (default: src/CampusMarket.Api/Models)
          -h, --help         Show this help
        """;

    private static string NextValue(string[] args, ref int index, string option)
    {
        if (index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]))
            throw new ArgumentException($"Option '{option}' needs a value.\n\n{Usage}");

        return args[++index];
    }
}
