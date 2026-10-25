---
name: unit-testing
description: Write or complete the xUnit unit tests of one slice or class of the CampusMarket API, and measure coverage with coverlet + ReportGenerator. Use when asked to add unit tests, raise coverage, or set up the coverage report. Produces test files, hand-written fakes, the coverage configuration, a justified exclusions file, the HTML/XML report and exactly five README lines.
---

# Unit tests and coverage

You write the unit tests of one slice (or one class) and you make the coverage report reproducible. You do not change production behaviour to make a test pass.

## Input

- **Scope:** a slice folder (for example `src/CampusMarket.Api/Features/Listings/PublishListing`) or a class (for example `Listing`). Required. If the user does not name one, use every slice or class that has no test.
- **Test project:** `tests/CampusMarket.UnitTests/` (xUnit, references `CampusMarket.Api`).

## Hard rules

1. **xUnit only.** `[Fact]` for one case, `[Theory]` + `[InlineData]` for the same rule with different data. No NUnit, no MSTest.
2. **No mocking library.** No Moq, NSubstitute or FakeItEasy. Write the fakes by hand in `tests/CampusMarket.UnitTests/Fakes/`, implementing the real interface. A fake is ten lines; a mocking framework hides the contract.
3. **Real code first.** For a happy path or a normal domain failure, use the real `InMemory*Repository` and `InMemoryUnitOfWork`. Use a failing fake **only** for a branch the real implementation cannot produce (a repository that fails on `AddAsync`, a unit of work that fails on `SaveChangesAsync`, a concurrent delete between `GetByIdAsync` and `DeleteAsync`).
4. **One behaviour per test.** The name says what is asserted: `<Method>_<Scenario>` or `<Method>_<Scenario>_<Expected>`, for example `HandleAsync_UpdatesNameAndEmail` or `HandleAsync_ReturnsConflict_WhenListingIsNotDraft`. Never `Test1` or `Works`.
5. **Arrange, Act, Assert.** Three blocks, no logic in the assertion, no `Thread.Sleep`. Prefer asserting the returned `Result` **and** the stored state (`GetByIdAsync` / `GetAllAsync`) when the slice writes.
6. **Time is injected.** Never use `DateTimeOffset.UtcNow` in a test that depends on time. Use `FixedTimeProvider` (below) and pass the same instant to the command setup.
7. **Expected errors are not exceptions.** Assert `result.IsSuccess == false` plus `result.Error!.Type` and `result.Error.Code`. Use `ResultAssert.Failed` for the common case. Never `Assert.Throws` for a business failure.
8. **Do not change production code to raise coverage.** If a line is unreachable or is infrastructure (composition root, HTTP endpoint, generated code), exclude it with a justification instead of adding a fake-only branch or a `#pragma`.
9. **Existing tests must keep passing.** You may add tests, never delete or rename a test that another member wrote.
10. **Coverage has a scope.** Only the API assembly is measured. The scope and the exclusions are configured in the test `.csproj` files (one scope per test project); every exclusion appears in `docs/coverage/EXCLUSIONS.md` with a one-line reason.

## Test project layout

```
tests/CampusMarket.UnitTests/
├── Common/            Result, Error, Error → HTTP
├── Domain/            Email, Money, Listing, Member, Reservation
├── Features/
│   ├── Listings/      <Slice>HandlerTests + ListingValidationTests
│   ├── Members/       <Slice>HandlerTests + MemberValidationTests
│   └── Reservations/  ReserveListingHandlerTests
├── Infrastructure/    InMemory*RepositoryTests
├── Fakes/             FixedTimeProvider, FailingUnitOfWork, Failing*Repository
├── TestData.cs        builders: NewMember, Draft, InStatus, WithId
└── ResultAssert.cs    Failed(result, type, code)
```

## Shapes you must reuse

`tests/CampusMarket.UnitTests/Fakes/FixedTimeProvider.cs`
```csharp
namespace CampusMarket.UnitTests.Fakes;

/// <summary>Deterministic clock: the same instant for every call.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
```

`tests/CampusMarket.UnitTests/Fakes/FailingUnitOfWork.cs`
```csharp
using CampusMarket.Api.Common;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.UnitTests.Fakes;

/// <summary>Unit of work that fails the commit, to test the handler's `saved` branch.</summary>
internal sealed class FailingUnitOfWork(Error error) : IUnitOfWork
{
    public Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(Result.Failure(error));
}
```

`tests/CampusMarket.UnitTests/Fakes/FailingListingRepository.cs`
```csharp
using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;

namespace CampusMarket.UnitTests.Fakes;

/// <summary>Decorates the real repository and fails only the call selected by a test.</summary>
internal sealed class FailingListingRepository(IListingRepository inner) : IListingRepository
{
    public Error? AddError { get; set; }
    public Error? UpdateError { get; set; }
    public bool DeleteReturnsFalse { get; set; }

    public Task<Result> AddAsync(Listing listing, CancellationToken cancellationToken = default)
        => AddError is null ? inner.AddAsync(listing, cancellationToken) : Task.FromResult(Result.Failure(AddError));

    public Task<Result<Listing>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => inner.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default)
        => inner.GetAllAsync(cancellationToken);

    public Task<Result> UpdateAsync(Listing listing, CancellationToken cancellationToken = default)
        => UpdateError is null ? inner.UpdateAsync(listing, cancellationToken) : Task.FromResult(Result.Failure(UpdateError));

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => DeleteReturnsFalse ? Task.FromResult(false) : inner.DeleteAsync(id, cancellationToken);
}
```

Write the same decorator for `IMemberRepository` and `IReservationRepository` when the slice needs them.

## Test shape

```csharp
[Fact]
public async Task HandleAsync_ReturnsNotFound_WhenListingDoesNotExist()
{
    var handler = new PublishListingHandler(new InMemoryListingRepository(), new InMemoryUnitOfWork());

    var result = await handler.HandleAsync(new PublishListingCommand(Guid.NewGuid(), Guid.NewGuid()));

    ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
}
```

For a class that maps an `Error`/`Result` to `IResult`, assert the status code through `IStatusCodeHttpResult` (executing the result would need a full host just for JSON serialization):

```csharp
private static int StatusOf(IResult result)
    => Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode!.Value;

Assert.Equal(StatusCodes.Status409Conflict, StatusOf(error.ToHttpResult()));
```

## Coverage setup (do this once per repository)

**1. Packages.** `coverlet.msbuild` in every test project and ReportGenerator as a local tool (the integration project needs its own reference when it exists):

```bash
dotnet add tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj package coverlet.msbuild
dotnet new tool-manifest                       # only the first time (creates ./dotnet-tools.json)
dotnet tool install dotnet-reportgenerator-globaltool
```

**2. Settings.** In `tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj`:

```xml
<PropertyGroup>
  <CollectCoverage>false</CollectCoverage>
  <CoverletOutputFormat>cobertura</CoverletOutputFormat>
  <CoverletOutput>./TestResults/coverage/coverage</CoverletOutput>
  <Include>[CampusMarket.Api]*</Include>
  <ExcludeByAttribute>ExcludeFromCodeCoverage,GeneratedCodeAttribute,CompilerGeneratedAttribute</ExcludeByAttribute>
  <ExcludeByFile>**/obj/**/*.cs</ExcludeByFile>
  <Exclude>[CampusMarket.Api]Program,[CampusMarket.Api]*Endpoint*,[CampusMarket.Api]*Module,[CampusMarket.Api]*Request,[CampusMarket.Api]CampusMarket.Api.Infrastructure.PersistenceServiceCollectionExtensions,[CampusMarket.Api]CampusMarket.Api.Infrastructure.Ef.*,[CampusMarket.Api]System.Text.RegularExpressions.Generated.*</Exclude>
</PropertyGroup>
```

`CollectCoverage` stays `false` in the file so a normal `dotnet test` is fast; the command turns it on.

**3. Commands (from the repository root).**

```bash
# tests + coverage, XML (Cobertura)
dotnet test tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj \
  /p:CollectCoverage=true

# coverage report (HTML + text summary) from the Cobertura XML
dotnet tool run reportgenerator \
  -reports:tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml \
  -targetdir:tests/CampusMarket.UnitTests/TestResults/coverage/report \
  -reporttypes:"Html;TextSummary;Cobertura"

# view it
xdg-open tests/CampusMarket.UnitTests/TestResults/coverage/report/index.html
```

The console prints the module table (line, branch, method). The HTML report is the artefact to show in class. `TestResults/` is generated output and must stay untracked (`.gitignore`).

### Integration coverage (when a second test project exists)

Coverlet must be configured in **every** test project. The integration project measures exactly the code that unit tests exclude (EF Core adapters, endpoints, `Program`), so give it the same `Include` but no business `Exclude`:

```xml
<PackageReference Include="coverlet.msbuild" Version="10.1.0" />
<CollectCoverage>false</CollectCoverage>
<CoverletOutputFormat>cobertura</CoverletOutputFormat>
<CoverletOutput>./TestResults/coverage/coverage</CoverletOutput>
<Include>[CampusMarket.Api]*</Include>
<ExcludeByAttribute>ExcludeFromCodeCoverage,GeneratedCodeAttribute,CompilerGeneratedAttribute</ExcludeByAttribute>
<ExcludeByFile>**/obj/**/*.cs</ExcludeByFile>
```

Run each suite with `/p:CollectCoverage=true` and merge the two Cobertura files:

```bash
dotnet tool run reportgenerator \
  -reports:"tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml;tests/CampusMarket.IntegrationTests/TestResults/coverage/coverage.cobertura.xml" \
  -targetdir:tests/CampusMarket.IntegrationTests/TestResults/coverage/combined \
  -reporttypes:"Html;TextSummary;Cobertura"
```

Report the unit number as the primary figure (the assignment asks for unit coverage) and the combined number as the end-to-end picture.

## Allowed exclusions (write them to `docs/coverage/EXCLUSIONS.md`)

| Excluded | Why (one line) |
|---|---|
| `Program` | Composition root: wiring and middleware only, no business logic; covered by the Postman/integration runs. |
| `*Endpoint*` | HTTP adapter: binds the request, calls the handler and maps the result; no logic (CQRS skill, rule 6). Covered by the Postman collections. |
| `*Module` | DI registration of the slice's handlers; no behaviour. |
| `*Request` | Pure input records bound by the framework; no logic. |
| `PersistenceServiceCollectionExtensions` | Composition root that selects the provider; wiring only. |
| `Infrastructure/Ef/*` | EF Core + SQLite adapters. Their unit is the database contract, so they are covered by `tests/CampusMarket.IntegrationTests` (real SQLite, `WebApplicationFactory`); unit-testing them would test EF Core, not our logic. |
| `System.Text.RegularExpressions.Generated.*` | Source-generated regex code, not written by hand. |
| `GeneratedCodeAttribute`, `CompilerGeneratedAttribute`, `ExcludeFromCodeCoverage` | Compiler-synthesised members (async state machines, records) and code the team explicitly opted out. |
| `**/obj/**/*.cs` | Build-generated sources under `obj/`; not source code. |

Every row above must also appear in `docs/coverage/EXCLUSIONS.md`; the assignment grades that every exclusion is justified.

## The five README lines (exactly five)

Append this block to `README.md`, under the testing section, changing nothing else:

```markdown
**Unit tests and coverage.** Run `dotnet test tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj` to execute the suite.
Add `/p:CollectCoverage=true` to that command to collect line and branch coverage in `tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml`.
Restore the report tool once with `dotnet tool restore`, then run `dotnet tool run reportgenerator -reports:tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml -targetdir:tests/CampusMarket.UnitTests/TestResults/coverage/report -reporttypes:"Html;TextSummary;Cobertura"`.
Open `tests/CampusMarket.UnitTests/TestResults/coverage/report/index.html` in a browser to inspect coverage per class.
Every exclusion, with its justification, is listed in `docs/coverage/EXCLUSIONS.md`.
```

## Self-check (run it before you report back)

1. `dotnet build CampusMarket.slnx` → 0 errors, 0 warnings.
2. `dotnet test tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj` → all green, and the count grew by the number of tests you added.
3. `dotnet test ... /p:CollectCoverage=true` for **each** test project → the module table prints and each `coverage.cobertura.xml` exists.
4. `dotnet tool run reportgenerator ...` → `report/index.html` exists; when a second test project exists, the merged `combined/index.html` exists too.
5. Naming: `grep -rhoE "public (async )?(Task|void) [A-Za-z0-9_]+" tests/CampusMarket.UnitTests --include=*Tests.cs | sed -E 's/public (async )?(Task|void) //'` and confirm every name matches `^[A-Za-z]+_[A-Za-z0-9]+` (at least `Method_Scenario`). No `Test1`.
6. No mocking package: `grep -rn "Moq\|NSubstitute\|FakeItEasy" tests/` returns nothing.
7. No wall clock: `grep -rn "DateTimeOffset.UtcNow\|DateTime.UtcNow" tests/` returns nothing.
8. Exclusions match the docs: every `Include`/`Exclude`/`ExcludeByAttribute`/`ExcludeByFile` entry in both test `.csproj` files has a row or a scope note in `docs/coverage/EXCLUSIONS.md`.
9. `git status --short` shows the new test files, the `.csproj`, `docs/coverage/EXCLUSIONS.md`, `dotnet-tools.json` and the five README lines; no `bin/`, `obj/` or `TestResults/`.
