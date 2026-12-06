# Coverage exclusions and scopes

Coverage is collected with **coverlet.msbuild** (`dotnet test ... /p:CollectCoverage=true`) and
rendered with **ReportGenerator**. Coverlet is configured in **both** test projects:

- **Unit scope** — `tests/CampusMarket.UnitTests`. Measures the API assembly (`[CampusMarket.Api]*`)
  minus the exclusions below. This is the primary figure for the unit-testing deliverable.
- **Integration scope** — `tests/CampusMarket.IntegrationTests`. Measures the same assembly with no
  business exclusions, so it covers the EF Core adapters, the endpoints and `Program` that the unit
  scope excludes.
- **Combined** — ReportGenerator merges both Cobertura files into one end-to-end report.

The integration project uses the same `ExcludeByAttribute` and `ExcludeByFile` as the unit project
(rows 8 and 9) and **no** `Exclude`, so EF Core, endpoints and `Program` stay in scope.

## Unit-scope exclusions

Every row is configured in `tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj`, except the
last one: residual lines that coverlet cannot exclude individually.

| # | Excluded | Configured as | Justification |
|---|----------|---------------|---------------|
| 1 | `Program` | `Exclude` | Composition root: builds the host, registers DI and maps the route groups. No business logic; exercised end-to-end by the Postman collections and the integration tests. |
| 2 | `*Endpoint*` | `Exclude` | HTTP adapter (CQRS skill, rule 6): binds the request, calls the handler and maps the `Result` to `IResult`. No logic of its own; exercised by the Postman collections and the integration tests. The pattern also removes the compiler-generated `<HandleAsync>d__N` state machines. |
| 3 | `*Module` | `Exclude` | Registers the slice handlers in DI (`ListingsModule`, `MembersModule`). Wiring only. |
| 4 | `*Request` | `Exclude` | Pure input records bound by the framework (`CreateListingRequest`, ...). No behaviour. |
| 5 | `PersistenceServiceCollectionExtensions` | `Exclude` | Composition root that selects the persistence provider. Wiring only. |
| 6 | `Infrastructure/Ef/*` | `Exclude` | EF Core + SQLite adapters. Their contract is the database, so they are covered by `tests/CampusMarket.IntegrationTests` (real SQLite + `WebApplicationFactory`); unit-testing them would test EF Core, not our logic. |
| 7 | `System.Text.RegularExpressions.Generated.*` | `Exclude` | Source-generated regex implementation, not hand-written. |
| 8 | `GeneratedCodeAttribute`, `CompilerGeneratedAttribute` | `ExcludeByAttribute` | Compiler-synthesised members (record members, async state machines). |
| 9 | `**/obj/**/*.cs` | `ExcludeByFile` | Build-generated sources under `obj/` (assembly attributes and generated files); not source code. |
| 10 | `CreateListingHandler.cs:55`, `CreateMemberHandler.cs:35`, `UpdateMemberHandler.cs:38` | not configurable | Defensive re-checks after the slice validators. Each validator applies the same rules as the domain factory/update method, so these branches are unreachable through the handlers. They are kept as guards and are the main uncovered business lines in the unit scope. The remaining uncovered lines are `SuggestPriceHandler`/`MlNetPriceSuggester` const declarations (inlined by the compiler) and the defensive `float.IsFinite` guard in `MlNetPriceSuggester`, which a valid trained model does not hit. Both condition switches and the model/metadata paths are covered. |

## ML schema and trainer

`src/CampusMarket.Ml` contains only the ML.NET schema and metadata shared by the API and the
trainer. `tools/CampusMarket.ModelTrainer` is a developer tool that produces the model artifact; it
is not part of the API runtime. Both are outside the `[CampusMarket.Api]*` coverlet scope, and
Sonar's `sonar.coverage.exclusions` also excludes them so the quality gate measures the API and the
tests that exercise it. The runtime adapter `MlNetPriceSuggester` stays in the API scope and is
covered by unit tests for missing/invalid artifacts and by the integration test that loads the real
model.

## DTOs and mapping classes

The assignment lists "pure DTOs and mapping classes" as candidates for exclusion. We only exclude the
**input** records (`*Request`), which are bound by the framework and have no logic. The `*Command` and
`*Query` records and the mapping records (`*Response`, `ListingSummary`, `MemberSummary`) are **not**
excluded: they are exercised through the handler and mapping tests and reach 100% line coverage, so
excluding them would hide real coverage instead of protecting the metric.

## Results

| Scope | Lines | Branches | Methods | Tests |
|---|---:|---:|---:|---:|
| **Unit** | **98.3%** (1413/1438) | **94.6%** (506/535) | **98.9%** (179/181) | 387 |
| Integration | 73.3% (1670/2278) | 49.8% (349/701) | 76.2% (230/302) | 48 |
| Combined | **94.9%** (2162/2278) | **86.4%** (606/701) | **94.7%** (286/302) | 435 |

The integration and combined scopes are lower because the integration suite has 48 end-to-end tests;
they cover the main EF Core/HTTP paths (including R8 concurrency), the ML.NET price-suggestion
contract and the persistence-provider registration switches, not every branch. The unit scope is the
number the unit-testing deliverable reports.

## Reproducing

```bash
# 1. unit coverage
dotnet test tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj /p:CollectCoverage=true
dotnet tool restore
dotnet tool run reportgenerator \
  -reports:tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml \
  -targetdir:tests/CampusMarket.UnitTests/TestResults/coverage/report \
  -reporttypes:"Html;TextSummary;Cobertura"

# 2. integration coverage
dotnet test tests/CampusMarket.IntegrationTests/CampusMarket.IntegrationTests.csproj /p:CollectCoverage=true

# 3. combined report (unit + integration)
dotnet tool run reportgenerator \
  -reports:"tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml;tests/CampusMarket.IntegrationTests/TestResults/coverage/coverage.cobertura.xml" \
  -targetdir:tests/CampusMarket.IntegrationTests/TestResults/coverage/combined \
  -reporttypes:"Html;TextSummary;Cobertura"
```

The HTML reports are generated into `TestResults/` (untracked) and regenerated on demand.
