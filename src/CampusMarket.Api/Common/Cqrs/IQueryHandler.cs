namespace CampusMarket.Api.Common.Cqrs;

/// <summary>Handles a query. A query only reads: it never changes state.</summary>
public interface IQueryHandler<in TQuery, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
}
