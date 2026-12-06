using CampusMarket.ModelTrainer;

try
{
    return ModelTrainer.Run(args);
}
catch (Exception exception)
{
    await Console.Error.WriteLineAsync($"Training failed: {exception.Message}");
    return 1;
}
