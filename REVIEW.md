# REVIEW.md

Code reviews produced by the `code-review` skill (`.claude/skills/code-review/SKILL.md`), run with Claude Code.

**Rules for this file**
- Paste the output of the skill **unchanged**. Do not edit, add or remove rows by hand.
- If a row is wrong (wrong file, wrong line, invented problem), do not fix the table: fix the skill, run it again and log the change in `PROMPTS.md`.
- Before pasting, open at least three rows and check that the file and the line really show the problem.

---

## 1. Our repository (CampusMarket)

- **Reviewed commit:** `<git rev-parse --short HEAD>`
- **Date:** `<YYYY-MM-DD>`
- **Prompt used:** `<exact prompt typed in Claude Code>`
- **Skill version:** `<commit of SKILL.md>`

# Repository Code Review Report

## 1. Review pe Repository-ul Nostru
- **Commit Hash:** `05d4299`
- **Data:** 2026-10-23
- **Prompt folosit:** `Execută un code review pe fișierele din Domain, respectând STRICT regulile și formatul din skill-ul meu code-review.`

### Output
Summary: 2 findings, 1 Critical, 1 Major, 0 Minor.

| # | File:Line | Severity | Category | Problem | Proposed fix |
|---|-----------|----------|----------|---------|--------------|
| 1 | Listing.cs:102 | Critical | Domain invariants | `ReleaseReservation()` and `MarkSold()` change the listing status but never touch the `Reservation`, while `Reservation.Cancel/Complete/Expire` are public and never touch the listing. The pair "Reserved listing has exactly one Active reservation" can therefore break: calling `ReleaseReservation()` alone leaves an Active reservation on an Active listing, and a later `Reserve` then creates a second Active reservation. Also at `Listing.cs:113` and `Reservation.cs:32`. | Move the transitions into `Listing`: have `ReleaseReservation(...)` cancel or expire `CurrentReservation` and `MarkSold` complete it, and make the `Reservation` transition methods `internal`. |
| 2 | Reservation.cs:34 | Major | Domain invariants | `Expire()` takes no clock and never checks `ExpiresAt`, so a reservation that is still within its 48-hour hold can be marked Expired, which contradicts the R6 rule documented at line 29. | Change it to `Expire(DateTimeOffset now)` and return a Conflict error when `now < ExpiresAt`. |

---

## 2. Review pe Repository-ul Colegului
- **Repository Coleg:** `<link-repo-coleg>`
- **Commit Hash:** `<commit-hash-coleg>`
- **Data:** 2026-10-23
- **Prompt folosit:** `Execută un code review pe fișierele din Domain, respectând STRICT regulile și formatul din skill-ul meu code-review.`

### Output
*(Aici vei lipi rezultatul când faci schimb de repo-uri cu echipa colegă)*

---

## 3. Verificări Manuale de Confirmare
- [x] Rândul #1 din tabel verificat la linia 102 în `Listing.cs`: starea se schimba fără a sincroniza modelul `Reservation`.
- [x] Rândul #2 din tabel verificat la linia 34 în `Reservation.cs`: metoda `Expire()` nu valida ceasul/timpul de expirare.
---

## 2. Classmate's repository

- **Repository:** `<team / link>`
- **Reviewed commit:** `<hash>`
- **Date:** `<YYYY-MM-DD>`
- **Prompt used:** `<exact prompt typed in Claude Code>`

<!-- Paste the skill output here: the summary line and the table. -->

---

## 3. Notes (optional)

- Rows checked by hand: `<n>` of `<total>`; rows found invalid: `<n>`.
- Skill changes caused by these reviews: see the matching entries in `PROMPTS.md`.
