using CampusMarket.Api.Infrastructure.Ef;
using CampusMarket.Api.Features.Auth;
using System.Net.Http.Json;
using System.Text.Json;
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
    private readonly TestAuthEmailSender _emailSender;
    private HttpClient? _client;
    private readonly List<HttpClient> _memberClients = [];

    private EfCoreApiFactory(bool emailConfigured)
    {
        _connectionString = $"Data Source=CampusMarket_{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _connection = new SqliteConnection(_connectionString);
        _emailSender = new TestAuthEmailSender(emailConfigured);
    }

    public HttpClient Client => _client ?? throw new InvalidOperationException("The test client has not been created.");
    public TestAuthEmailSender EmailSender => _emailSender;
    internal sealed record TestMember(Guid Id, string Name, string Email, HttpClient Client);

    public async Task<TestMember> CreateMemberAsync(string name, string email)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        _memberClients.Add(client);

        using var registerResponse = await client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/register",
            new { name, email, password = "CampusMarket-Test-Password-12" });
        registerResponse.EnsureSuccessStatusCode();
        var registration = await registerResponse.Content.ReadFromJsonAsync<JsonElement>();
        var memberId = registration.GetProperty("id").GetGuid();
        var confirmationToken = _emailSender.GetConfirmationToken(email);

        using var confirmationResponse = await client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/confirm-email",
            new { email, token = confirmationToken });
        confirmationResponse.EnsureSuccessStatusCode();

        using var currentResponse = await client.GetAsync("/api/v1/auth/me");
        currentResponse.EnsureSuccessStatusCode();

        return new TestMember(memberId, name, email, client);
    }

    public static async Task<EfCoreApiFactory> CreateAsync(bool emailConfigured = true)
    {
        await StartupLock.WaitAsync();
        var oldProvider = Environment.GetEnvironmentVariable(ProviderEnvironmentVariable);
        var oldConnectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);

        var factory = new EfCoreApiFactory(emailConfigured);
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
            services.RemoveAll<IAuthEmailSender>();
            services.AddSingleton<IAuthEmailSender>(_emailSender);
        });
    }

    public override async ValueTask DisposeAsync()
    {
        try
        {
            _client?.Dispose();
            foreach (var client in _memberClients)
                client.Dispose();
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
