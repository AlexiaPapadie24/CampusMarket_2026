using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using CampusMarket.Api.Features.Auth;
using CampusMarket.Api.Features.Offers;
using CampusMarket.Api.Features.Listings;
using CampusMarket.Api.Features.Listings.SuggestPrice;
using CampusMarket.Api.Features.Members;
using CampusMarket.Api.Features.Messages;
using CampusMarket.Api.Features.Reservations;
using CampusMarket.Api.Features.Reservations.CancelReservation;
using CampusMarket.Api.Features.Reservations.GetMemberReservations;
using CampusMarket.Api.Features.Reservations.ReserveListing;
using CampusMarket.Api.Infrastructure;

[assembly: InternalsVisibleTo("CampusMarket.IntegrationTests")]

var builder = WebApplication.CreateBuilder(args);

// Every clock-dependent rule reads the time from TimeProvider (R6).
builder.Services.AddSingleton(TimeProvider.System);

// Enums travel as their names ("Textbooks", "Good", ...) instead of numbers.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// Persistence is selected from "Persistence:Provider" (defaults to InMemory).
builder.AddPersistence();

// Browser authentication uses Identity-backed SQLite accounts and cookie sessions.
builder.Services.AddAuthServices(builder.Configuration, builder.Environment);

// Unhandled failures become RFC 7807 ProblemDetails instead of leaking stack traces.
builder.Services.AddProblemDetails();

// Members: every handler registered against its CQRS interface.
builder.Services.AddMembersHandlers();

// Reservations: reserve listing handler.
builder.Services.AddScoped<ReserveListingHandler>();
builder.Services.AddScoped<GetMemberReservationsHandler>();
builder.Services.AddScoped<CancelReservationHandler>();

// Messages: buyer-seller chat per listing.
builder.Services.AddScoped<MessagesHandler>();

// Listings: every handler registered against its CQRS interface.
builder.Services.AddListingsHandlers();

// Offers: price negotiation between a buyer and a seller.
builder.Services.AddOffersHandlers();

// CORS — only the frontend origins listed in appsettings.json (Cors:AllowedOrigins) may call the API.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Load the ML.NET artifact once at startup. A missing or invalid file degrades to the baseline.
_ = app.Services.GetRequiredService<IPriceSuggester>();

app.UseExceptionHandler();

// HTTPS and HSTS are enforced outside Development; local HTTP development keeps working.
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Feature endpoints (one vertical slice each, endpoints hold no logic).
app.MapAuthEndpoints();
app.MapMembersEndpoints(app.Environment.IsDevelopment());
app.MapListingsEndpoints();      // group /api/v1/listings: CreateListing, GetListings, GetListingById, UpdateListing, DeleteListing, PublishListing, ConfirmSale, SuggestPrice
app.MapReservationsEndpoints();  // group /api/v1: ReserveListing, CancelReservation, GetMemberReservations
app.MapMessagesEndpoints();
app.MapOffersEndpoints();     // group /api/v1: MakeOffer, RespondToOffer, GetMyOffers

await app.RunAsync();

/// <summary>Exposed so the integration tests can use WebApplicationFactory.</summary>
partial class Program;
