# REVIEW.md

Code reviews produced by the `code-review` skill (`.claude/skills/code-review/SKILL.md`), run with Claude Code.

**Rules for this file**
- Paste the output of the skill **unchanged**. Do not edit, add or remove rows by hand.
- If a row is wrong (wrong file, wrong line, invented problem), do not fix the table: fix the skill, run it again and log the change in `PROMPTS.md`.
- Before pasting, open at least three rows and check that the file and the line really show the problem.

---

## 1. Our repository (CampusMarket)

- **Reviewed commit:** `05d4299`
- **Date:** 2026-10-23
- **Prompt used:** `Execută un code review pe fișierele din Domain, respectând STRICT regulile și formatul din skill-ul meu code-review.`
- **Skill version:** `v3`

Summary: 2 findings, 1 Critical, 1 Major, 0 Minor. Scope: 7 files (Result.cs, Member.cs, Enums.cs, Listing.cs, Reservation.cs, Email.cs, Money.cs).

| # | File:Line | Severity | Category | Problem | Proposed fix |
|---|-----------|----------|----------|---------|--------------|
| 1 | `src/CampusMarket.Api/Domain/Listing.cs:142` | Critical | Domain invariants | `ReleaseReservation()` and `MarkSold()` change the listing status but never touch the `Reservation`, while `Reservation.Cancel/Complete/Expire` are public and never touch the listing. The pair "Reserved listing has exactly one Active reservation" can therefore break: calling `ReleaseReservation()` alone leaves an Active reservation on an Active listing, and a later `Reserve` then creates a second Active reservation. Also at `Listing.cs:153` and `Reservation.cs:32`. | Move the transitions into `Listing`: have `ReleaseReservation(...)` cancel or expire `CurrentReservation` and `MarkSold` complete it, and make the `Reservation` transition methods `internal`. |
| 2 | `src/CampusMarket.Api/Domain/Reservation.cs:34` | Major | Domain invariants | `Expire()` takes no clock and never checks `ExpiresAt`, so a reservation that is still within its 48-hour hold can be marked Expired, which contradicts the R6 rule documented at line 29. | Change it to `Expire(DateTimeOffset now)` and return a Conflict error when `now < ExpiresAt`. |

**Resolution (2026-10-31):** both findings are fixed on the current branch. `Listing.CancelReservation`, `ExpireReservation` and `MarkSold` now own the reservation transition, and `Reservation.Cancel` / `Complete` / `Expire(now)` are `internal`; `Expire(now)` rejects a clock before `ExpiresAt`. The reserve handler also persists the expired-hold cleanup before the R5 check.

---

## 2. Classmate's repository

- **Repository:** https://github.com/ioana-onut/CampusMarket.git
- **Reviewed commit:** `29a7dd5`
- **Date:** 2026-10-25
- **Prompt used:** `Use the code-review skill to review this repository from the root. Follow the skill's output format exactly.`

# Review of the skills written by the other team

Reviewer: Ioana (our team). Subject: the five skills the other team wrote for the CampusMarket assignment ("CQRS, unit tests and integration tests, built only with your own Claude skills").

## Scope and honesty note

- This review covers **the five `SKILL.md` files only**. I did not see the other team's repository, so I did **not** review their generated code, their tests, their coverage report or their `PROMPTS.md`. Nothing below claims anything about what their skills actually produced.
- The assignment's `REVIEW.md` table (the one produced by running a `code-review` skill on a classmate's repository) is a separate deliverable. It needs a real run of our skill in Claude Code on their cloned repository. This document does not replace it.
- Every row below was checked against the uploaded file at the cited line. File names are the names of the uploaded files:

| Uploaded file | Skill |
|---|---|
| `SKILL.md` | `unit-testing` |
| `SKILL-2.md` | `integration-testing` |
| `SKILL-3.md` | `efcore-sqlite-repositories` |
| `SKILL-4.md` | `cqrs` |
| `SKILL-5.md` | `code-review` |

## Severity and categories used for skills

| Severity | Meaning |
|---|---|
| **Critical** | The skill makes Claude break an assignment rule or produce contradictory or broken output. |
| **Major** | A graded requirement is not fully covered, or a design choice will lead to a real defect. |
| **Minor** | Ambiguity or polish that can make runs differ or checks less precise. |

Categories: Assignment compliance, Cross-skill consistency, Internal consistency, Clarity and specificity, Verification steps, Safety.

## Findings

**Summary:** 8 findings, 0 Critical, 2 Major, 6 Minor. Scope: 5 skill files (`SKILL.md`, `SKILL-2.md`, `SKILL-3.md`, `SKILL-4.md`, `SKILL-5.md`).

| # | File:Line | Severity | Category | Problem | Proposed fix |
|---|-----------|----------|----------|---------|--------------|
| 1 | `SKILL.md:285` | Major | Assignment compliance | The coverage settings exclude `<ExcludeByAttribute>ExcludeFromCodeCoverage,GeneratedCodeAttribute,CompilerGeneratedAttribute</ExcludeByAttribute>`, but the "Allowed exclusions" table (lines 311-318), which the skill writes unchanged to `docs/coverage/EXCLUSIONS.md` (line 320), lists neither generated nor compiler-generated code. The assignment requires every exclusion to be listed with a one-line justification. | Add a row for `GeneratedCodeAttribute` and `CompilerGeneratedAttribute` (for example "async state machines and compiler-synthesized members; not written by hand") to the table, so `EXCLUSIONS.md` matches the configured exclusions. |
| 2 | `SKILL-4.md:169` | Major | Cross-skill consistency | `IUnitOfWork.SaveChangesAsync` returns plain `Task`, so a database error cannot travel as a `Result`. The efcore skill then has to accept that two simultaneous identical favorites end as `DbUpdateException` and HTTP 500 (`SKILL-3.md:152`), while the assignment says expected failures must not throw. | In the cqrs skill make the method `Task<Result> SaveChangesAsync(...)`, have the EF unit of work map a unique-index violation to `Error.Conflict`, and make handlers return `saved.Error!` on failure. Then delete the "Known limitation" paragraph in the efcore skill and update `FakeUnitOfWork` in the unit-testing skill. |
| 3 | `SKILL-5.md:53` | Minor | Internal consistency | The Critical definition includes "the build/tests cannot pass", but line 9 forbids `dotnet build` and `dotnet test`, and the skill requires every finding to be verified in a file. The reviewer can never confirm that case. | Remove that clause, or replace it with "a compile error that is visible by reading the code, with the offending line quoted". |
| 4 | `SKILL-2.md:42` | Minor | Clarity and specificity | The folder layout lists `FixedTimeProvider.cs`, and line 95 uses `new FixedTimeProvider(Now)`, but this skill never shows the class. The unit-testing skill defines its own in another project, so Claude has to guess its shape here. | Add the three-line class (`public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider { public override DateTimeOffset GetUtcNow() => now; }`) to the integration-testing skill. |
| 5 | `SKILL-2.md:190` | Minor | Clarity and specificity | The `UpdateMember` failure case reads "404 unknown id (or 400 invalid email, old values kept)". The "or" leaves the required failure test open, so different runs can generate different tests. | Require both: one test for 404 with an unknown id and one for 400 with an invalid email that checks the stored values are unchanged. |
| 6 | `SKILL-4.md:15` | Minor | Clarity and specificity | The description (line 3) says to use the skill to "add a command or query slice, or refactor an existing slice", but the body says "Convert the whole API in one run" and its steps change the shared building blocks, the domain, the repositories and `Program.cs`. Using it to add one slice would redo everything. | Add a short "Adding a single slice" section (only the new folder, its handler registration and its tests), or narrow the description to the one-time conversion. |
| 7 | `SKILL-4.md:558` | Minor | Verification steps | Self-check 4 is `grep -rn "try" src/CampusMarket.Api/Features`. It matches any text containing "try" (for example `Entry`, `Registry`, `country`), so it can report problems that are not there, while the other skills use word boundaries (`SKILL.md:347`). | Use a whole-word search: `grep -rnw "try" src/CampusMarket.Api/Features`. |
| 8 | `SKILL-5.md:4` | Minor | Safety | The front matter (lines 1-4) has only `name` and `description`. "Read-only" is enforced by text alone, even though line 9 lists many forbidden commands. The `git status --porcelain` check (line 144) only detects damage after it happened. | Add an `allowed-tools` line limited to reading and the few `git` commands the skill needs (check the exact syntax for your Claude Code version). |

## What the other team did well

- **`cqrs` (`SKILL-4.md`)**: complete shapes with real code (`Result`, handler interfaces, HTTP mapping, a full `CreateListing` example), an error-type table, a "behaviour that must be preserved" table, the exact list of the 15 slices, and a ten-point self-check with `grep` commands.
- **`efcore-sqlite-repositories` (`SKILL-3.md`)**: one hard rule ("no file under `Features/` may change") that can be checked mechanically with `git diff --stat`, a precise mapping table (value object, primitive collections, enums as strings), a unique index as the real guard against duplicates, and scoped lifetimes.
- **`unit-testing` (`SKILL.md`)**: the coverage scope is the `Include` filter, exact commands, fakes with real code, a naming regex in the self-check, an exclusions table, and the 5 README lines the assignment asks for.
- **`integration-testing` (`SKILL-2.md`)**: a complete factory with one open SQLite connection, a fresh database per test (one factory per test instance, no shared fixtures), a rule that every test asserts status code, body and database state, a minimum-coverage table for all 15 slices, and an explicit isolation test.
- **`code-review` (`SKILL-5.md`)**: the rule that the cited line must contain the quoted code (never a brace or an attribute) makes line numbers reliable, a guard against reporting unreachable `throw` guard clauses as findings, and a self-check that nothing in the target changed.

---

## 3. Notes (optional)

- Rows checked by hand: `2` of `2`; rows found invalid: `0`.
- Skill changes caused by these reviews: see the matching entries in `PROMPTS.md`.
