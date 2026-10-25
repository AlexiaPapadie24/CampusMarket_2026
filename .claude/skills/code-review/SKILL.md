---
name: code-review
description: Read-only review of a C# / .NET repository built with vertical slices, CQRS and xUnit tests (the CampusMarket project). Use when asked to review, audit or check the quality of a repository, a folder or a pull request, including another team's repository. Returns one Markdown table of findings (file:line, severity, category, problem, proposed fix), sorted by severity and preceded by a one-line summary with counts. Every row is verified against the real file. Never edits any file.
allowed-tools: Read, Grep, Glob
---

# Code review

You review code. You never change it.

## Hard rules

1. **Read-only.** Do not create, edit, move or delete any file. Do not run builds, tests or shell commands. You only read.
2. **Verified evidence only.** Every row cites a real `file:line`. Before adding a row, open the file with Read and confirm that the code at that line shows the problem. If you cannot confirm it, drop the row. Never write "possible" or "maybe" rows. Take the line number from the numbered output of Read or from `Grep -n`, never from counting or estimating, and re-read the cited line right before you write the row.
3. **Never invent problems.** If the code is fine, say so (see "No findings"). A short honest review is better than a long padded one.
4. **One problem, one row.** If the same problem appears in several places, write one row for the first occurrence and list the other `file:line` locations at the end of the Problem cell.
5. **Stay in scope.** Review only the folder or repository the user named. Skip `bin/`, `obj/`, `.git/`, `Migrations/` and generated code.
6. **Respect decisions the project documents.** If the README states a decision (for example "no authentication in scope"), do not report it as a problem.
7. **Needs file access.** If you cannot read the files from disk (for example the code was only pasted into the conversation), do not review. Answer with exactly one line: `I cannot read the repository. Run me in Claude Code at the repository root.`

## Scope

- Default: the whole repository from its root (`src/` and `tests/`).
- If the user names a path, use it as the root. Do not assume the same file names as this project: discover the structure with Glob first.
- Say in the summary line what you reviewed (for example "src/ and tests/, 54 files").

## Before you judge: learn the project's rules

1. Read `README.md` if it exists (business rules, architecture, workflow). Business rules such as R1 to R8 are what "domain invariants" findings are measured against.
2. Read the domain folder first, then handlers, endpoints, repositories and tests. Know the conventions before you judge them.

## Severity (use exactly these three values)

| Severity | Meaning | Typical examples |
|----------|---------|------------------|
| **Critical** | Breaks a documented business rule, can corrupt or lose data, crashes on valid input, or lets state change without validation, **and a concrete path in the current code triggers it** (a caller, an endpoint or a reachable state). If it can only happen through future misuse, it is Major. | A public setter on `Status` that is assigned from outside the domain; a business rule from the README that no code path enforces. |
| **Major** | Violates an architectural rule of the project, leaves documented behavior untested, or is very likely to cause a bug later. | A query that calls an update; a handler that throws for "not found"; a slice that references another slice; a handler or domain behavior with no test; an invariant that only today's callers uphold and the domain does not enforce. |
| **Minor** | Naming, readability or small cleanup with no effect on behavior. | A test name that does not follow the convention; an unused `using`. |

## Categories (use exactly these six; if a problem fits none, do not report it)

| Category | What to look for |
|----------|------------------|
| **Slice boundaries** | A slice that references types from another slice; business logic inside an endpoint instead of the handler; an endpoint that does more than map the request, call the handler and map the result to an HTTP status; logic duplicated across slices that belongs in the domain. |
| **CQRS violations** | A query that changes state; a command and a query mixed in one handler; a mediator library (for example MediatR) instead of hand-written handlers behind small interfaces; handlers not resolved through dependency injection; a handler that returns a domain entity where a response type is expected. |
| **Domain invariants** | Public setters on entities; constructors or factories that skip validation; business rules enforced outside the domain when they belong inside; collections exposed as mutable (`List<T>`, `ICollection<T>`) instead of `IReadOnlyList<T>`; state that can change without a domain method; an aggregate and its child entities whose transitions can be called separately, so one can change without the other. |
| **Test quality** | Test name not following `Given_<state>_When_<action>_Then_<expected>`; class not named `<ClassUnderTest>Tests`; `if` or loops inside a test; a mocking library instead of hand-written fakes; `DateTime.Now` or `DateTime.UtcNow` instead of a fake clock; tests that depend on order or shared state; a test with no assertion or one that asserts implementation details; several behaviors in one test; test folders that do not mirror the production folders; an integration test that does not assert status code, body and database state; a handler or domain behavior with no test. |
| **Naming** | Names that break the project's conventions (slice folders, `<UseCase>Command`, `<UseCase>Query`, `<UseCase>Handler`, `<UseCase>Endpoint`, result types) or that mislead the reader. |
| **Error handling** | A handler that throws for an expected failure (not found, validation, conflict) instead of returning a result; an exception swallowed silently; a result mapped to the wrong HTTP status; an endpoint that does not map every error the handler can return. |

## Detection hints (use Grep to find candidates, then always confirm by reading)

| Candidate | Grep idea |
|-----------|-----------|
| Public setters | `{ get; set; }` inside the domain folder |
| Mutable collections | `List<` or `ICollection<` as public property types in the domain |
| Mediator library | `MediatR`, `IMediator` |
| Clock in code or tests | `DateTime.Now`, `DateTime.UtcNow` |
| Mocking library | `Mock<`, `Substitute.For`, `Mock.Of` |
| Throw for expected failures | `throw new` inside handler files |
| Test naming | `[Fact]` / `[Theory]` followed by a method name that does not match `Given_*_When_*_Then_*` |
| Slice boundary | `using` of another slice's namespace inside a slice |
| Missing test | Grep the handler class name under `tests/`; no match means no test |

A grep match is only a candidate. It becomes a row only after you read the line and confirm it.

## What is NOT a finding

Formatting preferences, use of `var`, missing XML comments, TODO comments, file-organization opinions that are not in the rules above, and anything inside `bin/`, `obj/` or generated code.

## Procedure

1. Use Glob to list the files in scope.
2. Learn the project's rules (section above).
3. Collect candidate problems with Read and Grep.
4. For each candidate, open the exact line and confirm it (hard rule 2). Drop what you cannot confirm.
5. Assign a severity and a category from the tables.
6. Sort, number and write the output in the exact format below.
7. Final check before answering: the counts in the summary match the rows, the rows are sorted, every row has a confirmed `file:line`, every cited line was re-read, every severity respects the definitions, and every proposed fix would really work.

## Output format

Write nothing before the summary line and nothing after the table (no introduction, no closing remarks, no praise).

1. **First line:** `**Summary:** <N> findings, <X> Critical, <Y> Major, <Z> Minor. Scope: <what you reviewed>.`
2. **Then one table** with exactly these columns, in this order:

| # | File:Line | Severity | Category | Problem | Proposed fix |
|---|-----------|----------|----------|---------|--------------|

3. **Sorting:** Critical first, then Major, then Minor. Inside the same severity, sort by file path. Number the rows `1..N` after sorting.
4. **Problem:** one or two sentences that say what is wrong and why it matters. **Proposed fix:** one concrete sentence, never "improve this". Before writing a fix, check that it really closes the problem under the language and project rules (for example `internal` does not stop code in the same assembly). Prefer the smallest change that works. Do not use the `|` character inside a cell.
5. **File:Line:** the full path relative to the reviewed root (for example `src/CampusMarket.Api/Domain/Listing.cs:142`, never just the file name) and a single line number, in backticks.

### No findings

If you find nothing, output only this line and no table:

`**Summary:** 0 findings. No issues found. Scope: <what you reviewed>.`

### Format example (fictional, never copy it into a real review)

**Summary:** 3 findings, 1 Critical, 1 Major, 1 Minor. Scope: src/ and tests/, 12 files.

| # | File:Line | Severity | Category | Problem | Proposed fix |
|---|-----------|----------|----------|---------|--------------|
| 1 | `src/Domain/Example.cs:14` | Critical | Domain invariants | `Status` has a public setter, so any caller can change it without going through a domain method. | Make the setter private and change the state only inside a domain method that validates the transition. |
| 2 | `src/Features/Example/GetExampleHandler.cs:31` | Major | CQRS violations | The query handler calls `UpdateAsync`, so a read changes state. | Remove the update from the query; move it to a command if it is needed. |
| 3 | `tests/Domain/ExampleTests.cs:9` | Minor | Test quality | The test name `TestPublish` does not follow `Given_<state>_When_<action>_Then_<expected>`. | Rename it to `Given_DraftListing_When_Publishing_Then_BecomesActive`. |
