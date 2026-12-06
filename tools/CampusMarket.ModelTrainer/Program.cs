using CampusMarket.ModelTrainer;

try
{
    return ModelTrainer.Run(args);
}
catch (Exception exception)
{
    Console.Error.WriteLine($"Training failed: {exception.Message}");
    return 1;
}
