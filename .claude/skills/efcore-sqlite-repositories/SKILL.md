---
name: efcore-sqlite-repositories
description: "Use when implementing or reviewing CampusMarket EF Core and SQLite persistence: AppDbContext, entity mappings, EF repositories, Unit of Work, provider registration, and persistence configuration."
---

# EF Core and SQLite repositories

Generate only the CampusMarket persistence infrastructure that replaces the InMemory provider with EF Core and SQLite. Use the repository's actual domain types, repository interfaces, `Result`/`Error` conventions, and current persistence extension as the source of truth.

## Required first steps

1. Read `LAURA_CLAUDE_HANDOFF.md` at the repository root.
2. Inspect the current branch and worktree. Do not overwrite pre-existing files or discard unrelated changes.
3. Read the three repository interfaces, all InMemory repositories, `IUnitOfWork`, `InMemoryUnitOfWork`, the entities/value objects, `PersistenceServiceCollectionExtensions`, `Program.cs`, and project package references.
4. Confirm which EF Core/SQLite artifacts already exist before creating or changing anything.
5. Check dependency-injection lifetimes before implementing. EF `DbContext`, EF repositories, `EfUnitOfWork`, and every handler consuming those scoped services must be scoped. `Program.cs` now registers all six concrete Members/Reservations handlers as scoped; verify this against the current checkout.
6. If any affected handler has reverted to singleton registration, do not hide the issue by making EF services singleton, using a singleton `DbContext`, or replacing services only in a test host. Do not edit handlers, endpoints, or colleagues' module registrations. Report the exact mismatch and ask the team to restore the scoped registration in the composition root before validating EF through HTTP.
7. Report any contradiction between documented decisions and the repository, especially the README schema diagram showing foreign keys while the implementation agreement says not to introduce foreign keys that change InMemory behavior. Keep to the explicit persistence decision provided for this task; do not change README or introduce constraints that alter InMemory behavior. If an unresolved contradiction prevents a behavior-preserving mapping, stop and request a decision.

## Scope and allowed files

May create or change only persistence implementation/configuration files:

- New EF persistence types under `src/CampusMarket.Api/Infrastructure/` (including `AppDbContext`, entity configuration, EF repositories, and `EfUnitOfWork`).
- `src/CampusMarket.Api/Infrastructure/PersistenceServiceCollectionExtensions.cs`, only to register persistence services and select/configure the provider.
- `src/CampusMarket.Api/CampusMarket.Api.csproj`, only to add required EF Core/SQLite package references.
- `src/CampusMarket.Api/appsettings.json`, only to add the agreed `ConnectionStrings:CampusMarket` default.

Do not edit `Program.cs`, feature handlers, commands, queries, endpoints, validators, domain entities/value objects, repository interfaces, unit tests, colleagues' skills, `PROMPTS.md`, or unrelated files. Do not add CQRS, MediatR, migrations, or foreign-key constraints. Do not generate tests in this skill; integration tests are the separate `integration-testing` skill.

If any required change falls outside this scope, stop and request coordination rather than making it.

## Handler lifetime boundary

The assignment requirement “No slice or handler may change” protects handler/slice implementation and behavior. The team has approved changing only DI lifetimes for EF compatibility. `Program.cs` now registers the affected handlers as scoped; this does not change any handler class, constructor, logic, slice, endpoint, or repository interface.

The six scoped registrations are `CreateMemberHandler`, `UpdateMemberHandler`, `DeleteMemberHandler`, `GetMemberByIdHandler`, `GetMembersHandler`, and `ReserveListingHandler` in `src/CampusMarket.Api/Program.cs`. Preserve them. Listings handlers are already scoped through `ListingsModule`.

Do not implement EF persistence as singleton. Do not use `IDbContextFactory` or per-repository scopes as a workaround: independent contexts per repository call can break the shared unit of work expected by handlers. Do not change handler constructors, endpoint injection, or introduce a dispatcher.

## Repository contracts to preserve

Keep the interfaces exactly as declared in:

- `src/CampusMarket.Api/Domain/Listings/IListingRepository.cs`
- `src/CampusMarket.Api/Domain/Members/IMemberRepository.cs`
- `src/CampusMarket.Api/Domain/Reservations/IReservationRepository.cs`
- `src/CampusMarket.Api/Infrastructure/IUnitOfWork.cs`

Do not rename methods, change parameters or return types, or add members to these interfaces. Every async method retains its optional `CancellationToken`.

The required method shapes are:

```text
IListingRepository:
  Task<Result> AddAsync(Listing, CancellationToken)
  Task<Result<Listing>> GetByIdAsync(Guid, CancellationToken)
  Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken)
  Task<Result> UpdateAsync(Listing, CancellationToken)
  Task<bool> DeleteAsync(Guid, CancellationToken)

IMemberRepository:
  Task<Result> AddAsync(Member, CancellationToken)
  Task<Result<Member>> GetByIdAsync(Guid, CancellationToken)
  Task<Result<Member>> GetByEmailAsync(string, CancellationToken)
  Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken)
  Task<Result> UpdateAsync(Member, CancellationToken)
  Task<bool> DeleteAsync(Guid, CancellationToken)

IReservationRepository:
  Task<Result> AddAsync(Reservation, CancellationToken)
  Task<Result<Reservation>> GetByIdAsync(Guid, CancellationToken)
  Task<Result<Reservation>> GetActiveByListingIdAsync(Guid, CancellationToken)
  Task<IReadOnlyList<Reservation>> GetByBuyerIdAsync(Guid, CancellationToken)
  Task<IReadOnlyList<Reservation>> GetAllAsync(CancellationToken)
  Task<Result> UpdateAsync(Reservation, CancellationToken)
  Task<bool> DeleteAsync(Guid, CancellationToken)

IUnitOfWork:
  Task<Result> SaveChangesAsync(CancellationToken)
```

Use the exact existing error codes and meanings. Expected persistence/business failures return `Result` failures or the interface's `false`; do not leak expected database exceptions. Catch only known, relevant SQLite/EF exceptions and do not turn arbitrary failures into success-shaped results or generic conflicts. Let unexpected failures surface.

## Existing InMemory behavior that must remain equivalent

- Listing and reservation duplicate IDs fail with `Listing.DuplicateId` and `Reservation.DuplicateId`; member duplicate IDs fail with `Member.DuplicateId`. Never overwrite an existing row.
- Member email uniqueness applies on add and update, ignoring case. `Email.Create` trims and lowercases values. Email lookup trims the supplied search text and compares case-insensitively. Enforce uniqueness in the database as well as returning the expected `Member.EmailExists` conflict.
- `GetByIdAsync` returns the matching entity or the existing resource-specific `*.NotFound` result.
- `GetAllAsync` and `GetByBuyerIdAsync` return materialized list snapshots (`IReadOnlyList<T>`), not live collections. `GetByBuyerIdAsync` includes the buyer's reservations regardless of status.
- Missing rows on `UpdateAsync` return the existing resource-specific `*.NotFound` result. Failed concurrent replacement maps to the corresponding `*.ConcurrencyConflict` result.
- `DeleteAsync` returns `true` only when a row was removed and `false` if absent.
- `GetActiveByListingIdAsync` selects a reservation whose `ListingId` matches and whose `Status` is `ReservationStatus.Active`; preserve the current repository behavior and existing `Reservation.NotFound` result when none exists.
- `InMemoryUnitOfWork` succeeds immediately. The EF unit of work must commit staged repository changes and translate expected concurrency/database uniqueness conflicts to the established `Result` error contract.
- Keep repository operations staged until `SaveChangesAsync` where appropriate; handlers depend on a final save result. Do not add domain validation or change domain rules in persistence.

## Mapping and provider requirements

- Map the existing `Member`, `Listing`, `Reservation`, `Email`, and `Money` types without changing domain code. Respect private setters/private constructors and the listing-owned reservation collection.
- Persist `Email` as its normalized string value; configure a unique email index that preserves case-insensitive uniqueness.
- Configure `Listing.Version` for EF optimistic concurrency. The domain starts it at its existing initial value and increments it on state changes. A stale write must become the expected `Listing.ConcurrencyConflict` result, not an unhandled business exception.
- Store enum values as strings.
- Preserve `Money.Amount` as `decimal` with precision; do not convert it to `double`. Use a SQLite-compatible representation/conversion and verify exact round-trips for supported values.
- Use `EnsureCreated`, not migrations.
- Do not add relational foreign-key constraints unless the discrepancy has been resolved and explicitly approved. In particular, do not silently make persistence reject operations that the current InMemory repositories permit.
- Use configuration key `ConnectionStrings:CampusMarket`, with default `Data Source=campusmarket.db`. Preserve `Persistence:Provider` selection and the InMemory default. A configured unknown provider must continue to fail explicitly.
- Leave `AddInMemoryPersistence` registrations and behavior intact. Register EF `DbContext`, repositories, and unit of work as scoped.
- Only edit `PersistenceServiceCollectionExtensions.cs` for persistence registration. Do not alter handler registration or lifetimes there.

## Package security and nullable conversion checks

- Inspect the resolved transitive package graph after restore; do not infer the SQLite native package version from the top-level EF Core version.
- Check NuGet vulnerability advisories for the resolved `SQLitePCLRaw.lib.e_sqlite3` package. Do not leave a known High-severity vulnerable version unresolved or suppress NU1903.
- Prefer the smallest compatible non-vulnerable transitive dependency override. Verify the resolved bundle, provider, core, and native library versions after restore and run `dotnet list <api-project> package --vulnerable --include-transitive`.
- Do not upgrade unrelated EF Core or Microsoft.Extensions packages to fix one transitive native-library advisory.
- Match every EF value converter's model type to the mapped property, including nullable properties. `Listing.SoldPrice` is `Money?`; use a nullable-compatible converter and preserve EF's null-value behavior. Never remove nullability from the domain to silence a compiler warning.
- Require a clean API build with no newly introduced nullable-conversion warnings, including CS8620. Record any unrelated existing warnings explicitly.

## Procedure and completion checks

1. Finish the read-only inspection and note existing files, lifetimes, and design constraints.
2. Confirm all handlers consuming persistence are scoped. Implement the allowed EF infrastructure with every EF persistence service scoped.
3. Build/validate the infrastructure without changing handler lifetimes in `Program.cs`. If end-to-end startup or request validation is blocked by a later lifetime regression, report that accurately; do not mask it or claim it passed.
4. Inspect the final diff to confirm it contains no domain, feature, handler, endpoint, `Program.cs`, colleague, or test changes.
5. After a package manifest change, restore the API project and verify the resolved transitive versions and vulnerability audit. Build the API and confirm the nullable converter warning is absent.
6. Report changed files, validation, and unresolved issues. Do not proceed to integration tests in this step; integration testing is a separate step using `integration-testing`.
