---
name: integration-testing
description: "Use when creating CampusMarket ASP.NET Core integration tests for EF Core/SQLite persistence with WebApplicationFactory, HTTP requests, and isolated SQLite in-memory databases."
---

# CampusMarket persistence integration testing

Create integration-test infrastructure and tests that verify the API is wired to EF Core/SQLite and that persistence survives real HTTP requests. Keep the scope to persistence integration; do not reimplement domain or feature-handler unit tests.

## Required first steps

1. Read `LAURA_CLAUDE_HANDOFF.md` at the repository root.
2. Read this skill only after the EF Core infrastructure step has been completed and reviewed. Inspect current project files, package references, API registration, persistence implementation, and worktree before editing.
3. Verify `Persistence:Provider=EfCore` and `ConnectionStrings:CampusMarket` can be overridden by the test host without changing the production default.
4. Check the real handler and repository lifetimes. EF persistence and handlers that consume it must be scoped. `Program.cs` now registers `CreateMemberHandler`, `UpdateMemberHandler`, `DeleteMemberHandler`, `GetMemberByIdHandler`, `GetMembersHandler`, and `ReserveListingHandler` as scoped; verify that remains true. If any has reverted to singleton, stop before adding/running HTTP integration tests. Do not edit production files or override handler lifetimes in the test host to conceal the mismatch; report the exact prerequisite and request the composition-root change.
5. Confirm the EF implementation has a supported way to initialize a fresh schema with `EnsureCreated`. If the only way to proceed requires changes outside this skill's scope, stop and request coordination.

## Scope and allowed files

May create or change only:

- `tests/CampusMarket.IntegrationTests/` files: the integration test `.csproj`, `WebApplicationFactory`/fixture setup, and persistence-focused integration test files.
- The integration-test project reference/package references required by that project.
- A solution file only if the repository already has one that must be updated to include the new test project; the current repository has no `.sln`, so do not create one by default.

Do not change API production code, persistence code from the previous step, `Program.cs`, handlers, endpoints, domain code, repository interfaces, unit tests, other team members' skills, `README.md`, or `PROMPTS.md`. If a production fix is needed, stop and report it instead of expanding scope.

## Test host and database isolation

- Use `WebApplicationFactory<Program>` and real `HttpClient` HTTP requests to the API.
- Override configuration in the test host to select `Persistence:Provider=EfCore` and configure SQLite in-memory; do not alter the production appsettings default.
- Keep a SQLite in-memory anchor connection open for the entire lifetime of each test host/test. A unique named database with `Mode=Memory;Cache=Shared` may be used when multiple request-scoped `DbContext` instances must connect independently; each test must generate a unique database name. SQLite in-memory data disappears when its last open connection closes.
- Give every test its own host/connection/database. Initialize a newly created schema for each test with `EnsureCreated`; do not use migrations or share state across tests. Do not force concurrent request-scoped contexts to use the same `SqliteConnection` object.
- Dispose the client, factory/host, dependency-injection scopes, and open SQLite connection deterministically, including when test setup fails.
- Put connection disposal in a `finally` path so an exception while disposing the client or host cannot leak the SQLite connection. If setup fails after allocating the factory, dispose the partially initialized factory before rethrowing.
- Ensure test parallelism cannot cause databases or static/shared fixture state to be reused between tests.
- If selecting the provider requires process environment overrides, serialize host creation, save and restore the original environment values in `finally`, and never leave test configuration set for unrelated tests.
- Use a test DI scope to inspect persisted state through `AppDbContext` (or the project’s actual context API). The database assertion must verify state after the HTTP request, not just the in-memory response.
- Do not seed data by calling handlers directly. Use HTTP for the behavior under test; use direct context access only for setup/inspection when needed and without bypassing the HTTP action being tested.

## Test scope

Cover the persistence integration contract with a small, non-duplicative set of HTTP scenarios:

- Confirm the host selects the EF provider and initializes a clean SQLite schema.
- Exercise representative create/read/update/delete HTTP flows that demonstrate persisted data can be read back and that the expected HTTP status/body agree with database state.
- For each existing slice within the persistence-testing scope, cover a persistence happy path and a relevant failure path through its existing HTTP contract. In particular, exercise the existing ReserveListing route: verify both a rejected reservation leaves no reservation persisted and a successful reservation persists its row and the listing's Reserved state.
- Assert the relevant response body as well as the status for every request, including successful setup/create requests used by a later assertion.
- Include persistence-specific cases where they establish equivalence to existing InMemory behavior (for example unique member email and duplicate IDs where the public API permits observing them).
- Do not invent an endpoint or expose internal repository methods through new production endpoints. If an important repository behavior cannot be exercised by public HTTP endpoints, report the gap; do not change the API contract to test it.
- Do not add a concurrency/R8 integration scenario unless it is explicitly included in the current assignment scope. If it is out of scope, do not add test-only synchronization hooks; make no claim that HTTP-level concurrency behavior was verified.
- Assert HTTP status and relevant response body for each request, and assert persisted database state for the behavior being tested.

Do not add:

- Domain unit tests or value-object tests.
- Handler unit tests for Listings, Members, or Reservations.
- broad endpoint/business-rule test suites that duplicate colleagues' work.
- test-only production endpoints, domain changes, repository interface changes, or mocks in place of the real persistence stack.

## Procedure and completion checks

1. Verify the preceding EF Core implementation exists and all handlers that consume scoped persistence are registered scoped before setting up HTTP tests; otherwise report the prerequisite and stop without creating test files.
2. Add the isolated test project and per-test `WebApplicationFactory`/SQLite setup.
3. Add only infrastructure/persistence-focused integration cases that can be exercised through the existing HTTP contract.
4. Run the focused integration-test project if dependencies are already restored. Do not install packages unless a dependency-manifest change or missing-package validation failure requires it.
5. Review the diff to ensure production code and colleagues' unit tests remain untouched.
6. Ensure the project is included in the existing `CampusMarket.slnx` if one exists; do not create a new solution merely for the test project.
7. Report created/changed files, test results, coverage of persistence behaviors, and any blocked/unverifiable cases. Do not modify the EF implementation or production DI in this step.
