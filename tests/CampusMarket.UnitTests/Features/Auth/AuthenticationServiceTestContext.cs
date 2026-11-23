using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Auth;
using CampusMarket.Api.Infrastructure;
using CampusMarket.Api.Infrastructure.Ef;
using CampusMarket.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using AuthService = CampusMarket.Api.Features.Auth.AuthenticationService;

namespace CampusMarket.UnitTests.Features.Auth;

internal sealed class AuthenticationServiceTestContext : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _services;
    private readonly IServiceScope _scope;

    private AuthenticationServiceTestContext(
        SqliteConnection connection,
        ServiceProvider services,
        IServiceScope scope,
        TestAuthEmailSender emailSender,
        IUnitOfWork? unitOfWork)
    {
        _connection = connection;
        _services = services;
        _scope = scope;
        EmailSender = emailSender;
        Database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Users = scope.ServiceProvider.GetRequiredService<UserManager<CampusMarketIdentityUser>>();
        SignInManager = scope.ServiceProvider.GetRequiredService<SignInManager<CampusMarketIdentityUser>>();
        var members = new EfMemberRepository(Database);
        Service = new AuthService(
            Users,
            SignInManager,
            members,
            unitOfWork ?? new EfUnitOfWork(Database),
            Database,
            EmailSender);

        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext =
            new DefaultHttpContext { RequestServices = scope.ServiceProvider };
    }

    public AppDbContext Database { get; }
    public UserManager<CampusMarketIdentityUser> Users { get; }
    public SignInManager<CampusMarketIdentityUser> SignInManager { get; }
    public AuthService Service { get; }
    public TestAuthEmailSender EmailSender { get; }

    public static async Task<AuthenticationServiceTestContext> CreateAsync(
        bool emailConfigured = true,
        IUnitOfWork? unitOfWork = null)
    {
        var connection = new SqliteConnection(
            $"Data Source=AuthUnit_{Guid.NewGuid():N};Mode=Memory;Cache=Shared");
        await connection.OpenAsync();

        var emailSender = new TestAuthEmailSender(emailConfigured);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddHttpContextAccessor();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.AddIdentityCore<CampusMarketIdentityUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequiredUniqueChars = 1;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();
        services.AddSingleton<IHttpContextAccessor, TestHttpContextAccessor>();

        var serviceProvider = services.BuildServiceProvider();
        var scope = serviceProvider.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await database.Database.EnsureCreatedAsync();

        return new AuthenticationServiceTestContext(
            connection,
            serviceProvider,
            scope,
            emailSender,
            unitOfWork);
    }

    public async Task<CurrentMemberResponse> CreateConfirmedMemberAsync(
        string name,
        string email,
        string password = "CampusMarket-Test-Password-12")
    {
        var registered = await Service.RegisterAsync(
            new RegisterRequest(name, email, password),
            CancellationToken.None);
        if (!registered.IsSuccess)
            throw new InvalidOperationException(registered.Error!.Code);

        var token = EmailSender.GetConfirmationToken(email);
        var confirmed = await Service.ConfirmEmailAsync(
            new ConfirmEmailRequest(email, token),
            CancellationToken.None);
        if (!confirmed.IsSuccess)
            throw new InvalidOperationException(confirmed.Error!.Code);

        await SignInManager.SignOutAsync();
        return confirmed.Value;
    }

    public async Task<CampusMarketIdentityUser> CreateIdentityUserAsync(
        string email,
        bool emailConfirmed = false,
        string password = "CampusMarket-Test-Password-12")
    {
        var user = new CampusMarketIdentityUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = emailConfirmed
        };
        var created = await Users.CreateAsync(user, password);
        if (!created.Succeeded)
            throw new InvalidOperationException(string.Join(" ", created.Errors.Select(error => error.Code)));
        return user;
    }

    public async ValueTask DisposeAsync()
    {
        _scope.Dispose();
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

internal sealed class TestHttpContextAccessor : IHttpContextAccessor
{
    public HttpContext? HttpContext { get; set; }
}

internal sealed class TestAuthEmailSender(bool isConfigured = true) : IAuthEmailSender
{
    public bool IsConfigured { get; } = isConfigured;
    public Result SendResult { get; set; } = Result.Success();
    public List<(string Email, string Token, string? ReturnTo)> ConfirmationEmails { get; } = [];
    public List<(string Email, string Token)> PasswordResetEmails { get; } = [];

    public Task<Result> SendEmailConfirmationAsync(
        string email,
        string token,
        string? returnTo,
        CancellationToken cancellationToken)
    {
        ConfirmationEmails.Add((email, token, returnTo));
        return Task.FromResult(SendResult);
    }

    public Task<Result> SendPasswordResetAsync(string email, string token, CancellationToken cancellationToken)
    {
        PasswordResetEmails.Add((email, token));
        return Task.FromResult(SendResult);
    }

    public string GetConfirmationToken(string email)
        => ConfirmationEmails.Last(message => message.Email == email).Token;

    public string GetPasswordResetToken(string email)
        => PasswordResetEmails.Last(message => message.Email == email).Token;
}
