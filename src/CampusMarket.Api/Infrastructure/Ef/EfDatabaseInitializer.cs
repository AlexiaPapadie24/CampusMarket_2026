using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>
/// Creates the SQLite schema at startup with <c>EnsureCreated</c> (the team decided against
/// migrations). It lives here, as a hosted service, because <c>Program.cs</c> is not part of the
/// persistence scope. It holds no EF state: it only opens one scope at startup to resolve the
/// context, so it does not change any lifetime of the EF services.
/// </summary>
internal sealed class EfDatabaseInitializer : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public EfDatabaseInitializer(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
