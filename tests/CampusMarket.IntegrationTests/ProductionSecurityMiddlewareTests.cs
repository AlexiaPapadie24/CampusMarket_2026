using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>
/// Verifies the production-only transport middleware: HTTP is redirected to HTTPS and
/// HTTPS responses carry HSTS. Development keeps plain HTTP for local work.
/// </summary>
public sealed class ProductionSecurityMiddlewareTests
{
    [Fact]
    public async Task Given_HttpRequestOutsideDevelopment_When_CallingApi_Then_RedirectsToHttps()
    {
        await using var factory = new ProductionFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("http://campusmarket.test")
        });

        using var response = await client.GetAsync("/api/v1/listings");

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal("https", response.Headers.Location!.Scheme);
        Assert.Equal("campusmarket.test", response.Headers.Location.Host);
        Assert.Equal(443, response.Headers.Location.Port);
    }

    [Fact]
    public async Task Given_HttpsRequestOutsideDevelopment_When_CallingApi_Then_AddsHstsHeader()
    {
        await using var factory = new ProductionFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://campusmarket.test")
        });

        using var response = await client.GetAsync("/api/v1/listings");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.Contains("Strict-Transport-Security"));
    }

    private sealed class ProductionFactory : WebApplicationFactory<Program>
    {
        private readonly string _databasePath =
            Path.Combine(Path.GetTempPath(), $"campusmarket-security-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                // Keep the production run isolated from the developer database and from other tests.
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Persistence:Provider"] = "EfCore",
                    ["ConnectionStrings:CampusMarket"] = $"Data Source={_databasePath}",
                    ["https_port"] = "443"
                });
            });
            builder.ConfigureTestServices(services =>
                services.Configure<HttpsRedirectionOptions>(options => options.HttpsPort = 443));
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            try
            {
                File.Delete(_databasePath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The test result is already known; a leftover temp file is harmless.
            }
        }
    }
}
