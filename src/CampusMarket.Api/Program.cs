using System.Text.Json.Serialization;
using CampusMarket.Api.Features.Listings;
using CampusMarket.Api.Features.Listings.CreateListing;
using CampusMarket.Api.Features.Listings.DeleteListing;
using CampusMarket.Api.Features.Listings.GetListingById;
using CampusMarket.Api.Features.Listings.GetListings;
using CampusMarket.Api.Features.Listings.PublishListing;
using CampusMarket.Api.Features.Listings.UpdateListing;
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

// Slice handlers. They are stateless, so a singleton lifetime is enough.
builder.Services.AddSingleton<CreateMemberHandler>();
builder.Services.AddSingleton<UpdateMemberHandler>();
builder.Services.AddSingleton<DeleteMemberHandler>();
builder.Services.AddSingleton<GetMemberByIdHandler>();
builder.Services.AddSingleton<GetMembersHandler>();
builder.Services.AddSingleton<CreateListingHandler>();
builder.Services.AddSingleton<PublishListingHandler>();
builder.Services.AddSingleton<GetListingsHandler>();
builder.Services.AddSingleton<GetListingByIdHandler>();
builder.Services.AddSingleton<UpdateListingHandler>();
builder.Services.AddSingleton<DeleteListingHandler>();
builder.Services.AddSingleton<ReserveListingHandler>();

var app = builder.Build();

// Feature endpoints (one vertical slice each, endpoints hold no logic).
app.MapMembersEndpoints();       // group /api/members: CreateMember, GetMemberById, GetMembers, UpdateMember, DeleteMember
app.MapListingsEndpoints();      // group /api/listings: CreateListing, GetListings, GetListingById, UpdateListing, DeleteListing
app.MapPublishListingEndpoint();
app.MapReserveListingEndpoint();

app.Run();

/// <summary>Exposed so the integration tests can use WebApplicationFactory.</summary>
public partial class Program;
