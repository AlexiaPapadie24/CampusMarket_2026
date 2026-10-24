namespace CampusMarket.Api.Common.Cqrs;

/// <summary>Handles a command that changes state and returns a response.</summary>
public interface ICommandHandler<in TCommand, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}

/// <summary>Handles a command that changes state and returns no body (for example a delete).</summary>
public interface ICommandHandler<in TCommand>
{
    Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}
