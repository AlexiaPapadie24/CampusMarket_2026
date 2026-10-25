using CampusMarket.Api.Infrastructure.Ef;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CampusMarket.IntegrationTests;

internal sealed class EfCoreApiFactory : WebApplicationFactory<Program>, IAsyncDisposable
{
    private const string ProviderEnvironmentVariable = "Persistence__Provider";
    private const string ConnectionStringEnvironmentVariable = "ConnectionStrings__CampusMarket";
    private static readonly SemaphoreSlim StartupLock = new(1, 1);

    private readonly string _connectionString;
    private readonly SqliteConnection _connection;
    private HttpClient? _client;

    private EfCoreApiFactory()
    {
        _connectionString = $"Data Source=CampusMarket_{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _connection = new SqliteConnection(_connectionString);
    }

    public HttpClient Client => _client ?? throw new InvalidOperationException("The test client has not been created.");

    public static async Task<EfCoreApiFactory> CreateAsync()
    {
        await StartupLock.WaitAsync();
        var oldProvider = Environment.GetEnvironmentVariable(ProviderEnvironmentVariable);
        var oldConnectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);

        var factory = new EfCoreApiFactory();
        try
        {
            Environment.SetEnvironmentVariable(ProviderEnvironmentVariable, "EfCore");
            Environment.SetEnvironmentVariable(ConnectionStringEnvironmentVariable, factory._connectionString);

            try
            {
                factory._connection.Open();
                factory._client = factory.CreateClient();

                await using var scope = factory.Services.CreateAsyncScope();
                var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await database.Database.EnsureCreatedAsync();

                return factory;
            }
            catch
            {
                await factory.DisposeAsync();
                throw;
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable(ProviderEnvironmentVariable, oldProvider);
            Environment.SetEnvironmentVariable(ConnectionStringEnvironmentVariable, oldConnectionString);
            StartupLock.Release();
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connectionString));
        });
    }

    public override async ValueTask DisposeAsync()
    {
        try
        {
            _client?.Dispose();
        }
        finally
        {
            try
            {
                await base.DisposeAsync();
            }
            finally
            {
                await _connection.DisposeAsync();
            }
        }
    }
}
