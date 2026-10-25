# Coverage exclusions

Coverage is collected with **coverlet.msbuild** (`dotnet test ... /p:CollectCoverage=true`) and
rendered with **ReportGenerator**. The measured scope is the API assembly (`[CampusMarket.Api]*`);
the test assemblies and their dependencies are outside the scope.

Every exclusion below is configured in `tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj`,
except the last row: a residual line that coverlet cannot exclude individually.

| # | Excluded | Configured as | Justification |
|---|----------|---------------|---------------|
| 1 | `Program` | `Exclude` | Composition root: builds the host, registers DI and maps the route groups. No business logic; exercised end-to-end by the Postman collections. |
| 2 | `*Endpoint*` | `Exclude` | HTTP adapter (CQRS skill, rule 6): binds the request, calls the handler and maps the `Result` to `IResult`. No logic of its own; exercised by the Postman collections. The pattern also removes the compiler-generated `<HandleAsync>d__N` state machines. |
| 3 | `*Module` | `Exclude` | Registers the slice handlers in DI (`ListingsModule`, `MembersModule`). Wiring only. |
| 4 | `*Request` | `Exclude` | Pure input records bound by the framework (`CreateListingRequest`, ...). No behaviour. |
| 5 | `PersistenceServiceCollectionExtensions` | `Exclude` | Composition root that selects the persistence provider. Wiring only. |
| 6 | `Infrastructure/Ef/*` | `Exclude` | EF Core + SQLite adapters. Their contract is the database, so they are covered by `tests/CampusMarket.IntegrationTests` (real SQLite + `WebApplicationFactory`); unit-testing them would test EF Core, not our logic. |
| 7 | `System.Text.RegularExpressions.Generated.*` | `Exclude` | Source-generated regex implementation, not hand-written. |
| 8 | `GeneratedCodeAttribute`, `CompilerGeneratedAttribute` | `ExcludeByAttribute` | Compiler-synthesised members (record members, async state machines). |
| 9 | `CreateMemberHandler.cs:34` (`if (!created.IsSuccess)`) | not configurable | Defensive re-check after `CreateMemberValidator`. The validator and `Member.Create` apply the same name and email rules, so the branch is unreachable through the handler. Kept as a guard; it is the only uncovered line in the suite. |

## Result (unit scope)

| Metric | Value |
|--------|-------|
| Line coverage | 99.8% (760 of 761 lines) |
| Branch coverage | 98% (246 of 251 branches) |
| Method coverage | 100% (112 of 112 methods) |
| Unit tests | 248 passing |
| Integration tests (cover `Infrastructure/Ef/*`) | 3 passing |

The complete HTML report is generated in `tests/CampusMarket.UnitTests/TestResults/coverage/report/`
(untracked, regenerated on demand).
