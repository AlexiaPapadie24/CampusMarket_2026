using System.Text.Json.Serialization;
using CampusMarket.Api.Features.Listings;
using CampusMarket.Api.Features.Members.CreateMember;
using CampusMarket.Api.Features.Members.DeleteMember;
using CampusMarket.Api.Features.Members;
using CampusMarket.Api.Features.Members.GetMemberById;
using CampusMarket.Api.Features.Members.GetMembers;
using CampusMarket.Api.Features.Members.UpdateMember;
using CampusMarket.Api.Features.Reservations.ReserveListing;
using CampusMarket.Api.Infrastructure;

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

// Handlers use scoped repositories and Unit of Work with EF Core persistence.
builder.Services.AddScoped<CreateMemberHandler>();
builder.Services.AddScoped<UpdateMemberHandler>();
builder.Services.AddScoped<DeleteMemberHandler>();
builder.Services.AddScoped<GetMemberByIdHandler>();
builder.Services.AddScoped<GetMembersHandler>();
builder.Services.AddScoped<ReserveListingHandler>();

// Listings: every handler registered against its CQRS interface.
builder.Services.AddListingsHandlers();

var app = builder.Build();

// Feature endpoints (one vertical slice each, endpoints hold no logic).
app.MapMembersEndpoints();       // group /api/v1/members: CreateMember, GetMemberById, GetMembers, UpdateMember, DeleteMember
app.MapListingsEndpoints();      // group /api/v1/listings: CreateListing, GetListings, GetListingById, UpdateListing, DeleteListing, PublishListing
app.MapReserveListingEndpoint();

app.Run();

/// <summary>Exposed so the integration tests can use WebApplicationFactory.</summary>
public partial class Program;
