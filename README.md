# CampusMarket

**A second-hand marketplace for students**: textbooks, problem sets, laptops and lab equipment, with an AI module that suggests a fair asking price.

> **Quick start**
> 1. **Run the API:** `dotnet run --project src/CampusMarket.Api` (listens on `http://localhost:5080`, every route starts with `/api/v1`, SQLite storage by default).
> 2. **Import the Postman collections:** in Postman choose **Import** and select the collection files from the `postman/` folder.
> 3. **Run the requests** top to bottom in each folder, or use **Run collection** (details in [14. Running the Project](#14-running-the-project)).
>
> **Frontend:** From `frontend-react`, run `npm install` once and `npm run dev`, then open `http://localhost:5173`.

---

## Table of Contents

1. [Team](#1-team)
2. [Project Overview](#2-project-overview)
3. [Technology Stack](#3-technology-stack)
4. [Domain Model](#4-domain-model)
5. [Business Rules](#5-business-rules)
6. [Use Cases](#6-use-cases)
7. [Architecture](#7-architecture)
8. [API Specification](#8-api-specification)
9. [AI Module — SuggestPrice](#9-ai-module--suggestprice)
10. [Testing Strategy](#10-testing-strategy)
11. [Project Plan](#11-project-plan)
12. [Development Workflow](#12-development-workflow)
13. [Open Decisions](#13-open-decisions)
14. [Running the Project](#14-running-the-project)

---

## 1. Team

| Member | Responsibility |
|--------|----------------|
| **Păpădie Alexia** | Listing slices (CreateListing, PublishListing, UnpublishListing, GetListings with search and sort, GetListingById), ConfirmSale, SuggestPrice integration (`IPriceSuggester`, fake, fallback, endpoint) |
| **Alexa Ioana Ștefania** | Member and Reservation slices (CreateMember, ReserveListing, CancelReservation, GetMyReservations), 48h reservation expiry |
| **Moșneguțu Laura** | Infrastructure (EF Core, Repository, Unit of Work, `Result<T>`), concurrency rule (R8) with its integration test |
| **Mario Espejo** | Unit-testing skill, unit tests and coverage (coverlet + ReportGenerator); ML model: synthetic dataset, baseline, Train and Evaluate tools, retraining on real sales |

Shared responsibilities apply to every member, for their own work:
- unit tests and integration tests;
- Postman requests;
- the corresponding README section;
- at least one Pull Request review per week.

---

## 2. Project Overview

CampusMarket lets students sell and buy used study materials on campus.

### Main features

**Sellers**
- Create listings as drafts and publish them when ready.
- Receive an AI-based price suggestion before setting the asking price.
- Confirm the sale once a buyer has reserved the item.

**Buyers**
- Browse listings with category and price filters, with paging.
- Reserve a listing. The reservation holds the item for **48 hours**.

> **Implemented in this iteration:** members CRUD, listings CRUD and publish, reservations with 48h expiry and R8, confirm sale, the ML.NET price suggestion with baseline fallback, and the React frontend.
> **Planned:** cancel reservation, my reservations and retraining on real sales (UC3, UC8–UC10).

### Hard rule

When two buyers reserve the same listing at the same moment, **exactly one succeeds**. The other receives `409 Conflict`. Optimistic concurrency (EF Core `Version` token) and serialised transitions in the aggregate (in-memory) guarantee this.

### AI module

**SuggestPrice** is an ML.NET regression model trained on past sales. It answers the question every seller has: *"what should I ask for it?"*

The suggestion is advisory only. The seller always sets the final price.

---

## 3. Technology Stack

| Area | Choice |
|------|--------|
| Runtime / API | .NET 11, Minimal APIs |
| Code organization | Vertical slices |
| Application layer | CQRS with hand-written command and query handlers |
| Persistence | Repository + Unit of Work behind interfaces. **Implemented:** in-memory repositories (`ConcurrentDictionary<Guid, T>`, singleton) and EF Core + SQLite (`Persistence:Provider=EfCore`, configured by default). The SQLite provider enforces R8 with the `Listing.Version` concurrency token. |
| Member accounts | ASP.NET Core Identity, email confirmation, password recovery, HttpOnly cookie authentication and anti-forgery tokens |
| Error handling | `Result<T>` for expected errors; exceptions only for unexpected failures |
| Time | `TimeProvider` for all clock-dependent logic |
| Machine learning | ML.NET (`Microsoft.ML`, `Microsoft.ML.FastTree`) |
| Testing | xUnit with hand-written fakes, `FixedTimeProvider`, `WebApplicationFactory`, coverlet + ReportGenerator |
| Frontend | React 18, Vite, React Router |
| API testing | Postman collections |

---

## 4. Domain Model

### 4.1 Aggregates

| Aggregate | Attributes | Notes |
|-----------|------------|-------|
| **Member** | Id, Name, Email | Email is unique. A member can be both seller and buyer. |
| **Listing** | Id, SellerId, Title, Category, Condition, AskingPrice, OriginalPrice, AgeInMonths, Status, SoldPrice, Version | `Version` is the optimistic concurrency token. `SoldPrice` is set only when the listing is sold. |
| **Reservation** | Id, ListingId, BuyerId, CreatedAt, ExpiresAt, Status | `ExpiresAt = CreatedAt + 48h` |

### 4.2 Enumerations

| Enum | Values |
|------|--------|
| Category | `Textbooks`, `ProblemSets`, `Laptops`, `LabEquipment`, `Other` |
| Condition | `New`, `Good`, `Worn` |
| ListingStatus | `Draft`, `Active`, `Reserved`, `Sold` |
| ReservationStatus | `Active`, `Cancelled`, `Completed`, `Expired` |

### 4.3 Class diagram

```mermaid
classDiagram
    class Member {
        +Guid Id
        +string Name
        +Email Email
    }
    class Listing {
        +Guid Id
        +Guid SellerId
        +string Title
        +Category Category
        +Condition Condition
        +Money AskingPrice
        +Money OriginalPrice
        +int AgeInMonths
        +ListingStatus Status
        +Money SoldPrice
        +int Version
        +Publish() Result
        +Unpublish() Result
        +Reserve(buyerId, now) Result
        +CancelReservation(reservation) Result
        +ExpireReservation(reservation, now) Result
        +MarkSold(reservation, price) Result
    }
    class Reservation {
        +Guid Id
        +Guid ListingId
        +Guid BuyerId
        +DateTimeOffset CreatedAt
        +DateTimeOffset ExpiresAt
        +ReservationStatus Status
        +IsActive(now) bool
        +Cancel() Result «internal»
        +Complete() Result «internal»
        +Expire(now) Result «internal»
    }
    Member "1" --> "0..*" Listing : sells
    Member "1" --> "0..*" Reservation : holds
    Listing "1" --> "0..*" Reservation : is reserved by
```

### 4.4 Database schema

```mermaid
erDiagram
    MEMBER ||--o{ LISTING : sells
    MEMBER ||--o{ RESERVATION : holds
    LISTING ||--o{ RESERVATION : has

    MEMBER {
        guid Id PK
        string Name
        string Email UK
    }
    LISTING {
        guid Id PK
        guid SellerId FK
        string Title
        int Category
        int Condition
        decimal AskingPrice
        decimal OriginalPrice
        int AgeInMonths
        int Status
        decimal SoldPrice "nullable"
        int Version "concurrency token"
    }
    RESERVATION {
        guid Id PK
        guid ListingId FK
        guid BuyerId FK
        datetime CreatedAt
        datetime ExpiresAt
        int Status
    }
```

### 4.5 Listing lifecycle

```mermaid
stateDiagram-v2
    [*] --> Draft : CreateListing
    Draft --> Active : PublishListing
    Active --> Draft : UnpublishListing (take down)
    Active --> Reserved : ReserveListing
    Reserved --> Active : CancelReservation
    Reserved --> Active : reservation expired after 48h
    Reserved --> Sold : ConfirmSale
    Sold --> [*]
```

### 4.6 Reservation lifecycle

```mermaid
stateDiagram-v2
    [*] --> Active : ReserveListing
    Active --> Cancelled : CancelReservation
    Active --> Expired : now >= ExpiresAt
    Active --> Completed : ConfirmSale
    Cancelled --> [*]
    Expired --> [*]
    Completed --> [*]
```

### 4.7 Domain implementation

The domain layer lives in `src/CampusMarket.Api/Domain/` and holds the business rules, independent of HTTP, persistence and AI.

**Value objects** (`Domain/ValueObjects/`)

| Type | Rules |
|---|---|
| `Email` | trimmed and lowercased (so uniqueness is case-insensitive); required, max 254 characters, valid `x@y.z` format |
| `Money` | not negative, max 1,000,000, rounded to 2 decimals (`decimal`, never `double`) |

Both are `record`s with a private constructor and a static `Create()` that returns `Result<T>`, so an invalid instance cannot exist.

**Entities**

All entities have a `Guid Id`, private setters and a private parameterless constructor (for EF Core). State changes only through domain methods.

- **Member**: `Create` / `Update` validate the name (required, max 100) and the email.
- **Listing** (main aggregate): owns a private `_reservations` list exposed as a read-only snapshot. It validates on `CreateDraft` / `Update` (title 3-100 chars, valid category and condition, asking price > 0, original price > 0, age 0-600 months) and exposes the lifecycle methods `Publish`, `Unpublish`, `Reserve`, `CancelReservation`, `ExpireReservation` and `MarkSold`. `Version` is incremented on every state change (optimistic concurrency token, R8). State transitions are serialised with an internal lock so the in-memory provider also honours R8.
- **Reservation**: holds a listing for 48 hours. `Create` is `internal`, so reservations are only created through `Listing.Reserve(buyerId, now)`. `IsActive(now)` implements R6; `Cancel`, `Complete` and `Expire(now)` are `internal` and can only be called by `Listing`, so a reservation can never change state behind its aggregate. `Expire(now)` rejects a clock value before `ExpiresAt`.

**Where each rule is enforced**

| Rule | Enforced in | Response |
|---|---|---|
| R1 only a Draft can be published | `Listing.Publish()` | 400 `Listing.NotDraft` |
| only an Active listing can be taken down | `Listing.Unpublish()` | 400 `Listing.NotActive` |
| R2 only an Active listing can be reserved | `Listing.Reserve()` | 409 `Listing.NotAvailable` |
| R3 no reserving your own listing | `Listing.Reserve()` | 400 `Reservation.OwnListing` |
| R4 a sold listing cannot be reserved | `Listing.Reserve()` | 409 `Listing.Sold` |
| R5 max 3 active reservations per buyer | `ReserveListing` handler | 400 `Reservation.LimitReached` |
| R6 reservation expires after 48h | `Reservation.IsActive(now)` and `Listing.ExpireReservation(reservation, now)` | 409 `Reservation.NotExpired` if the clock is too early |
| Edit/delete only Draft or Active | `Listing.EnsureEditable()` | 409 `Listing.NotEditable` |

Expected failures are returned as `Result` / `Error` and never thrown. Time is passed in as a parameter (`now`, coming from `TimeProvider` in handlers), so expiry is fully testable. The domain rules are covered by unit tests in `tests/CampusMarket.UnitTests/Domain/`.

**Notes**

- Member emails are stored lowercase.
- `Listing.Version` starts at 1.
- R8 is enforced by EF Core's `Version` concurrency token when `Persistence:Provider=EfCore`, and by the aggregate's internal lock with the default in-memory provider.
- EF Core maps `Email` and `Money` through value converters; the private `_reservations` collection is not loaded as a navigation, so lifecycle methods receive the reservation explicitly.

---

## 5. Business Rules

| ID | Rule | Enforced in | Response |
|----|------|-------------|----------|
| R1 | Only a `Draft` listing can be published | `Listing.Publish()` | 400 `Listing.NotDraft` |
| R2 | Only an `Active` listing can be reserved | `Listing.Reserve()` | 409 `Listing.NotAvailable` |
| R3 | A seller cannot reserve their own listing | `Listing.Reserve()` | 400 `Reservation.OwnListing` |
| R4 | A sold listing cannot be reserved | `Listing.Reserve()` | 409 `Listing.Sold` |
| R5 | A buyer can hold at most **3** active reservations | `ReserveListing` handler | 400 `Reservation.LimitReached` |
| R6 | A reservation expires **48h** after creation | `Reservation.IsActive(now)` / `Listing.ExpireReservation(reservation, now)` via `TimeProvider` | 409 `Reservation.NotExpired` if forced too early |
| R7 | Only the seller can confirm a sale, and only for a `Reserved` listing | `ConfirmSale` handler | 403 / 409 |
| R8 | **Hard rule:** concurrent reservations of the same listing — only one succeeds | EF Core concurrency token on `Version` (SQLite) and serialised transitions in the aggregate (in-memory) | 409 `Listing.ConcurrencyConflict` / `Listing.NotAvailable` |

### Reservation expiry (R6)

Expiry is evaluated lazily, without a background job. A reservation is considered active only while:

```
Status == Active  &&  now < ExpiresAt
```

`now` comes from the injected `TimeProvider`.

When a handler finds a `Reserved` listing whose reservation is past `ExpiresAt`, it does two things before continuing:

1. Marks the reservation as `Expired`.
2. Returns the listing to `Active`.

The cleanup is saved immediately, before the R5 buyer-limit check. That way an expired hold is released even when the buyer's new reservation is rejected. This keeps the behaviour deterministic and fully testable with `FixedTimeProvider`.

### Concurrency control (R8)

SQLite has no `rowversion` type, so `Version` is an `int` configured with `.IsConcurrencyToken()`.

1. The domain increments `Version` on every state change.
2. EF Core issues `UPDATE ... WHERE Id = @id AND Version = @originalVersion`.
3. If no row is affected, EF Core throws `DbUpdateConcurrencyException`.
4. The Unit of Work catches the exception and returns a `Conflict` result.
5. The endpoint maps the `Conflict` result to `409`.

---

## 6. Use Cases

### 6.1 Actors

| Actor | Description |
|-------|-------------|
| **Seller** | Member who creates, prices, publishes and sells listings |
| **Buyer** | Member who browses and reserves listings |
| **System clock** | Triggers reservation expiry after 48h |
| **Price model** | Provides a price suggestion; never takes decisions |

### 6.2 Use case diagram

```mermaid
flowchart LR
    Seller(["👤 Seller"])
    Buyer(["👤 Buyer"])
    Clock(["⏱ System clock"])
    Model(["🤖 Price model"])

    subgraph System["CampusMarket"]
        UC1(("Register member"))
        UC2(("Create listing"))
        UC3(("Get price suggestion"))
        UC4(("Publish listing"))
        UC5(("Browse listings"))
        UC6(("View listing details"))
        UC7(("Reserve listing"))
        UC8(("Cancel reservation"))
        UC9(("Confirm sale"))
        UC10(("View my reservations"))
        UC11(("Expire reservation"))
    end

    Seller --- UC1
    Seller --- UC2
    Seller --- UC3
    Seller --- UC4
    Seller --- UC9
    Buyer --- UC1
    Buyer --- UC5
    Buyer --- UC6
    Buyer --- UC7
    Buyer --- UC8
    Buyer --- UC10
    Clock --- UC11
    UC3 --- Model
```

### 6.3 Use case specifications

#### UC1 — Register member
| | |
|---|---|
| **Slice** | `CreateMember` |
| **Actor** | Seller / Buyer |
| **Main flow** | The user submits a name and an email. The system creates the member and returns `201`. |
| **Alternative flows** | Email already registered → `409`. Invalid data → `400`. |

#### UC2 — Create listing
| | |
|---|---|
| **Slice** | `CreateListing` |
| **Actor** | Seller |
| **Precondition** | The seller exists. |
| **Main flow** | The seller submits title, category, condition, original price, age and asking price. The listing is created with status `Draft`. |
| **Alternative flows** | Invalid data → `400`. |

#### UC3 — Get price suggestion (AI)
| | |
|---|---|
| **Slice** | `SuggestPrice` |
| **Actor** | Seller |
| **Main flow** | The seller submits category, condition, age and original price. The system returns a suggested price and a range (± RMSE). |
| **Alternative flows** | Model unavailable → the deterministic baseline is returned with `mode: "baseline"`. |
| **Postcondition** | Nothing is changed; the seller decides the asking price. |

#### UC4 — Publish listing
| | |
|---|---|
| **Slice** | `PublishListing` |
| **Actor** | Seller |
| **Precondition** | The listing is `Draft` and belongs to the seller. |
| **Main flow** | The listing becomes `Active` and visible to buyers. |
| **Alternative flows** | Not a draft → `400`. Not the owner → `403`. |

#### UC5 — Browse listings
| | |
|---|---|
| **Slice** | `GetListings` |
| **Actor** | Buyer |
| **Main flow** | The buyer filters by category and price range. The system returns a paged list of `Active` listings. |
| **Alternative flows** | No results → `200` with an empty page. |

#### UC6 — View listing details
| | |
|---|---|
| **Slice** | `GetListingById` |
| **Actor** | Buyer |
| **Main flow** | The system returns the listing details. |
| **Alternative flows** | Listing not found → `404`. |

#### UC7 — Reserve listing
| | |
|---|---|
| **Slice** | `ReserveListing` |
| **Actor** | Buyer |
| **Precondition** | The listing is `Active`. The buyer has fewer than 3 active reservations. |
| **Main flow** | A reservation is created, expiring in 48h. The listing becomes `Reserved`. The system returns `201`. |
| **Alternative flows** | Own listing → `400`. Limit reached → `400`. Already reserved or sold → `409`. **Concurrent reservation → `409`.** |

#### UC8 — Cancel reservation
| | |
|---|---|
| **Slice** | `CancelReservation` |
| **Actor** | Buyer |
| **Precondition** | The reservation is active and belongs to the buyer. |
| **Main flow** | The reservation becomes `Cancelled`. The listing returns to `Active`. |
| **Alternative flows** | Not the owner → `403`. Reservation already inactive → `409`. |

#### UC9 — Confirm sale
| | |
|---|---|
| **Slice** | `ConfirmSale` |
| **Actor** | Seller |
| **Precondition** | The listing is `Reserved` with an active reservation. |
| **Main flow** | The listing becomes `Sold` and `SoldPrice` is recorded. The reservation becomes `Completed`. |
| **Alternative flows** | Not the owner → `403`. Reservation expired → `409`. |

#### UC10 — View my reservations
| | |
|---|---|
| **Slice** | `GetMyReservations` |
| **Actor** | Buyer |
| **Main flow** | The system returns all reservations of the buyer. Expired reservations are shown as `Expired`. |

#### UC11 — Expire reservation
| | |
|---|---|
| **Trigger** | System clock (lazy evaluation inside handlers) |
| **Main flow** | A reservation past `ExpiresAt` becomes `Expired`. The listing returns to `Active`. |

### 6.4 Sequence diagram — reserve listing (happy path)

```mermaid
sequenceDiagram
    actor Buyer
    participant EP as Endpoint
    participant H as ReserveListingHandler
    participant L as Listing
    participant UoW as UnitOfWork
    participant DB as SQLite

    Buyer->>EP: POST /api/v1/listings/{id}/reservations
    EP->>H: ReserveListingCommand
    H->>UoW: get listing + buyer active reservations
    UoW->>DB: SELECT
    DB-->>UoW: rows
    H->>L: Reserve(buyerId, now)
    L-->>H: Result.Success(reservation) (Status = Reserved, Version + 1)
    H->>UoW: add Reservation, SaveChanges
    UoW->>DB: UPDATE Listing WHERE Version = old, INSERT Reservation
    DB-->>UoW: 1 row affected
    H-->>EP: Result.Success(reservationId)
    EP-->>Buyer: 201 Created
```

### 6.5 Sequence diagram — concurrent reservation (hard rule)

```mermaid
sequenceDiagram
    actor A as Buyer A
    actor B as Buyer B
    participant API as ReserveListingHandler
    participant DB as SQLite

    par Simultaneous requests
        A->>API: POST /api/v1/listings/42/reservations
    and
        B->>API: POST /api/v1/listings/42/reservations
    end
    API->>DB: read Listing 42 (Version = 3) for A
    API->>DB: read Listing 42 (Version = 3) for B
    API->>DB: UPDATE ... SET Version = 4 WHERE Version = 3 (A)
    DB-->>API: 1 row affected
    API-->>A: 201 Created
    API->>DB: UPDATE ... SET Version = 4 WHERE Version = 3 (B)
    DB-->>API: 0 rows affected
    Note over API: DbUpdateConcurrencyException → Result.Conflict
    API-->>B: 409 Conflict
```

---

## 7. Architecture

### 7.1 Layered view of a slice

```mermaid
flowchart LR
    C(["Client / Postman"]) --> E["Endpoint<br/>no logic"]
    E --> H["CQRS Handler"]
    H --> D["Domain<br/>Member · Listing · Reservation"]
    H --> R["Repositories"]
    R --> U["Unit of Work"]
    U --> DB[("SQLite")]
    H --> T["TimeProvider"]
```

Each slice owns its request, response, handler, validator and endpoint. Slices do not call each other; shared logic lives in the domain. Endpoints of one resource are registered through an endpoint group (`MapGroup`), for example `ListingsEndpoints` maps every route under `/api/v1/listings`, and they return `TypedResults`.

### 7.2 AI module architecture

The handler depends only on the interface (port). The AI implementation can be swapped without changing the handler.

```mermaid
flowchart LR
    E["Endpoint<br/>no logic"] --> H["SuggestPrice Handler<br/>asks for a suggestion"]
    H --> I["IPriceSuggester<br/>interface · port"]
    I --> ML["MlNetPriceSuggester<br/>Models/price-model.zip"]
    I --> S["StubPriceSuggester<br/>tests only"]
    H -. "model unavailable or invalid" .-> B["Deterministic baseline<br/>sold/active comparables or condition/age formula"]
```

The artifact paths are configured in `appsettings.json`:

```json
{
  "PriceModel": {
    "ModelPath": "Models/price-model.zip",
    "MetadataPath": "Models/price-model.metrics.json"
  }
}
```

### 7.3 Solution structure

```
CampusMarket/
├── src/
│   └── CampusMarket.Api/
│       ├── Common/              Result<T>, Error, ApiRoutes, Result → HTTP mapping
│       ├── Domain/              Member, Listing, Reservation, enums, ValueObjects, repository interfaces
│       ├── Infrastructure/      in-memory repositories + Ef/ (AppDbContext, repositories, UnitOfWork)
│       ├── Features/
│       │   ├── Members/         CreateMember, GetMembers, GetMemberById, UpdateMember, DeleteMember
│       │   ├── Listings/        CreateListing, GetListings, GetListingById, UpdateListing, DeleteListing, PublishListing, ConfirmSale, SuggestPrice
│       │   └── Reservations/    ReserveListing (CancelReservation, GetMyReservations planned)
│       └── Program.cs
├── frontend-react/              React app (Vite), pages, components and frontend tests
├── tests/
│   ├── CampusMarket.UnitTests/
│   └── CampusMarket.IntegrationTests/
├── postman/
│   ├── CampusMarket.postman_collection.json
│   ├── CampusMarket.Listings.postman_collection.json
│   └── CampusMarket.EFCore-SQLite-Demo.postman_collection.json
├── docs/coverage/EXCLUSIONS.md
├── .claude/skills/             unit-testing, code-review, cqrs, efcore-sqlite-repositories, integration-testing
└── README.md
```

---

## 8. API Specification

All public routes are versioned under `/api/v1`. The prefix is defined once in
`src/CampusMarket.Api/Common/ApiRoutes.cs`, and `Created` responses point to the versioned location.

| Method | Route | Slice | Success | Status |
|--------|-------|-------|---------|--------|
| `POST` | `/api/v1/auth/register` | RegisterMember | 201 | Implemented |
| `GET` | `/api/v1/auth/csrf` | GetAuthCsrfToken | 200 | Implemented |
| `POST` | `/api/v1/auth/login` | LoginMember | 200 | Implemented |
| `POST` | `/api/v1/auth/logout` | LogoutMember | 204 | Implemented |
| `GET` | `/api/v1/auth/me` | GetCurrentMember | 200 | Implemented |
| `POST` | `/api/v1/auth/confirm-email` | ConfirmMemberEmail | 200 | Implemented |
| `POST` | `/api/v1/auth/resend-confirmation` | ResendMemberEmailConfirmation | 200 | Implemented |
| `POST` | `/api/v1/auth/forgot-password` | RequestPasswordReset | 200 | Implemented |
| `POST` | `/api/v1/auth/reset-password` | ResetMemberPassword | 200 | Implemented |
| `GET` | `/api/v1/members` | GetMembers | 200 | Implemented |
| `GET` | `/api/v1/members/{id}` | GetMemberById | 200 | Implemented |
| `POST` | `/api/v1/members` | CreateMember | 201 | Development-only; Admin role elsewhere |
| `PUT` | `/api/v1/members/{id}` | UpdateMember | 200 | Admin role required |
| `DELETE` | `/api/v1/members/{id}` | DeleteMember | 204 | Admin role required |
| `POST` | `/api/v1/listings` | CreateListing | 201 | Implemented |
| `GET` | `/api/v1/listings?category=&minPrice=&maxPrice=&search=&sort=&page=&pageSize=&sellerId=` | GetListings | 200 | Implemented (`sort`: `title`, `price`, `price-desc`, `discount`) |
| `GET` | `/api/v1/listings/{id}` | GetListingById | 200 | Implemented |
| `PUT` | `/api/v1/listings/{id}` | UpdateListing | 200 | Implemented |
| `DELETE` | `/api/v1/listings/{id}` | DeleteListing | 204 | Implemented |
| `POST` | `/api/v1/listings/{id}/publish` | PublishListing | 200 | Implemented |
| `POST` | `/api/v1/listings/{id}/unpublish` | UnpublishListing | 200 | Implemented (Active → Draft) |
| `POST` | `/api/v1/listings/{id}/reservations` | ReserveListing | 201 | Implemented |

Auth state-changing requests require a request token from `GET /api/v1/auth/csrf` in the
`X-CSRF-TOKEN` header. Confirmation and password-reset links are sent through Brevo's transactional
email API; tokens are not returned by the API or shown in the UI. The Brevo API key belongs in .NET
User Secrets or environment variables, never in `appsettings.json`. After email confirmation, the API
starts a cookie session. Listing and reservation routes are intentionally unchanged and do not yet
require the member auth cookie.
The schema is initialized with `EnsureCreated`; an existing SQLite file created before Identity
was added will need a planned schema migration or a fresh database before it can store accounts.
| `POST` | `/api/v1/reservations/{id}/cancel` | CancelReservation | 200 | Planned |
| `POST` | `/api/v1/listings/{id}/confirm-sale` | ConfirmSale | 200 | Implemented |
| `GET` | `/api/v1/members/{id}/reservations` | GetMyReservations | 200 | Planned |
| `POST` | `/api/v1/listings/price-suggestion` | SuggestPrice (ML.NET + baseline fallback) | 200 | Implemented |

`pageSize` is capped at 100; values below 1 fall back to the default of 20.

### Error mapping

| Result | HTTP status |
|--------|-------------|
| Validation error | 400 Bad Request |
| Forbidden | 403 Forbidden |
| Not found | 404 Not Found |
| Conflict / concurrency | 409 Conflict |

### Example — price suggestion

**Request**

```json
POST /api/v1/listings/price-suggestion
{
  "category": "Laptops",
  "condition": "Good",
  "ageInMonths": 24,
  "originalPrice": 3500
}
```

**Response (ML.NET model)**

```json
{
  "suggestedPrice": 2023.35,
  "min": 1961.80,
  "max": 2084.90,
  "rmse": 61.55,
  "mode": "model",
  "sampleSize": 0
}
```

`sampleSize` is the number of local sold listings for the requested category. It is `0` in the
example because the demo database has no sold laptops; the model still answers from its training
data. If `price-model.zip` is missing or invalid, the endpoint returns the deterministic baseline
with `mode: "baseline"`.

---

## 9. AI Module — SuggestPrice

> **Status:** implemented with ML.NET `FastTree`. The committed artifact was trained on **SYNTHETIC** data so the team can demo the flow before enough real sales exist. Retrain on real `Listing` rows with `Status = Sold` when available. If the artifact is missing or invalid, the endpoint gracefully returns the deterministic baseline.

### 9.1 Model

| Item | Decision |
|------|----------|
| Task | Regression |
| Trainer | `FastTree` (`Microsoft.ML.FastTree`), 20 leaves, 100 trees |
| Features | Category (one-hot), Condition (one-hot), AgeInMonths, ListPrice |
| Label | SoldPrice |
| Output | Suggested price, with range = suggestion ± RMSE measured on the test set |
| Artifact | `src/CampusMarket.Api/Models/price-model.zip` and `price-model.metrics.json`, loaded at API startup |

### 9.2 ML pipeline

```mermaid
flowchart LR
    CSV[("SYNTHETIC<br/>data/synthetic-sales.csv")] --> TR["Train tool<br/>FastTree regression"]
    DB[("SQLite<br/>Listings with Status = Sold")] -- "export" --> CSV2[("real-sales.csv")]
    CSV2 --> TR
    TR --> M["price-model.zip"]
    TR --> METRICS["price-model.metrics.json<br/>MAE · R² · RMSE vs baseline"]
    M --> API["API startup<br/>MlNetPriceSuggester"]
```

The **Train** tool performs the 80/20 split, trains the model, evaluates it against the baseline and writes both artifacts:

```bash
dotnet run --project tools/CampusMarket.ModelTrainer -- \
  --data data/synthetic-sales.csv \
  --output src/CampusMarket.Api/Models
```

The default arguments already point to the synthetic CSV and the API model folder, so the short form also works:

```bash
dotnet run --project tools/CampusMarket.ModelTrainer
```

### 9.3 Data

| Phase | Source |
|-------|--------|
| Phase 1 | **SYNTHETIC** dataset: `data/synthetic-sales.csv`, 1,500 generated rows. It is deliberately noisy and is not real market data. |
| Phase 2 | Real sales exported from `Listing` rows with `Status = Sold` and a non-null `SoldPrice`. |

Export real sales from the SQLite database and retrain:

```bash
sqlite3 src/CampusMarket.Api/campusmarket.db -header -csv \
  "SELECT Category, Condition, AgeInMonths, OriginalPrice AS ListPrice, SoldPrice
     FROM Listings
    WHERE Status = 'Sold' AND SoldPrice IS NOT NULL;" \
  > data/real-sales.csv

dotnet run --project tools/CampusMarket.ModelTrainer -- --data data/real-sales.csv
```

### 9.4 Evaluation

The Train tool uses an 80/20 train/test split (seed 42) and reports MAE, R² and RMSE for:

- the model;
- the baseline: the average sold price per category learned from the **training** split.

Current synthetic-data results:

| Metric | Model | Baseline (category average) |
|--------|-------|-----------------------------|
| MAE | 23.72 | 183.81 |
| R² | 0.9739 | 0.3138 |
| RMSE | 61.55 | 315.69 |

The model beats the baseline on this synthetic set. These numbers are **not** evidence of real-world
accuracy: the synthetic generator and the model share the same features, so the result mainly proves
that the training/evaluation pipeline works. The tool prints `Model beats baseline: NO` and exits
with code `2` when the model loses, so the result is never hidden.

### 9.5 Design principles

- **Advisory only.** The suggestion is never applied automatically. All business rules stay in the domain, independent of AI.
- **Model integration.** `MlNetPriceSuggester` loads the artifact once at API startup. `SuggestPriceHandler` asks it first and falls back to the deterministic baseline when it is unavailable.
- **Condition-sensitive baseline.** If the model is missing, comparable sold or asking prices are adjusted by a condition multiplier
  (`New` 1.15, `Good` 1.00, `Worn` 0.70) before averaging. Changing the condition therefore changes the
  suggestion even when the category already has comparables; without comparables, the fallback formula applies.
- **Evaluation is not a unit test.** Model quality depends on data, so it is measured by the Train tool, not asserted in xUnit.
- **Graceful degradation.** If the model file is missing, invalid, or cannot be loaded, the endpoint returns the baseline with `mode: "baseline"`.

### 9.6 Known pitfalls

| Pitfall | Mitigation |
|---------|------------|
| **Cold start**: a category with no local sales | The model can still answer from its training data; `sampleSize` reports `0`. If the artifact is absent, use the category/global baseline. |
| **Synthetic data circularity**: the model learns the generator's own formula | Label it SYNTHETIC, keep results separate, and retrain on real sales before making claims. |
| **Overfitting** on a small dataset | Limit trees/leaves and compare train and test error in the Train tool output. |

---

## 10. Testing Strategy

| Level | Scope | Tools |
|-------|-------|-------|
| **Unit** | Domain rules R1–R7; handlers with hand-written fake repositories; 48h expiry; validation and response mapping; in-memory R8 transition | xUnit, hand-written fakes, `FixedTimeProvider` |
| **Integration** | Real SQLite through `WebApplicationFactory`: HTTP CRUD persistence, duplicate email, reservation flow, and **R8 concurrency** (two parallel reservations → exactly one `201` and one `409`) | xUnit, `WebApplicationFactory` |
| **API** | Every implemented endpoint: happy path and main error cases | Postman collections |
| **AI** | ML.NET endpoint contract, model-loaded path, missing/invalid model fallback and baseline behaviour; model quality by the Train tool | xUnit, Train tool |

**Unit tests and coverage.** Run `dotnet test tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj` to execute the suite.
Add `/p:CollectCoverage=true` to that command to collect line and branch coverage in `tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml`.
Restore the report tool once with `dotnet tool restore`, then run `dotnet tool run reportgenerator -reports:tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml -targetdir:tests/CampusMarket.UnitTests/TestResults/coverage/report -reporttypes:"Html;TextSummary;Cobertura"`.
Open `tests/CampusMarket.UnitTests/TestResults/coverage/report/index.html` in a browser to inspect coverage per class.
Every exclusion, with its justification, is listed in `docs/coverage/EXCLUSIONS.md`.

---

## 11. Project Plan

```mermaid
gantt
    title CampusMarket — semester plan
    dateFormat  YYYY-MM-DD
    axisFormat  %d %b

    section Setup
    Planning, repository, README        :active,  p1, 2026-10-12, 7d
    Solution skeleton, EF Core, UoW     :         p2, 2026-10-19, 7d

    section Business slices
    Members and Listings (write)        :         s1, 2026-10-26, 7d
    Listings (read, filters, paging)    :         s2, 2026-11-02, 7d
    Reservations                        :         s3, 2026-11-09, 7d
    Hard rule — concurrency             :crit,    s4, 2026-11-16, 7d
    ConfirmSale and expiry              :         s5, 2026-11-23, 7d

    section AI module
    ML.NET compatibility check          :         a0, 2026-10-19, 7d
    Synthetic dataset and baseline      :         a1, 2026-10-26, 14d
    Train and Evaluate tools            :         a2, 2026-11-09, 14d
    SuggestPrice integration            :         a3, 2026-11-30, 7d
    Retraining on real sales            :         a4, 2026-12-07, 7d

    section Delivery
    Postman and integration tests       :         d1, 2026-11-30, 14d
    Hardening                           :         d2, 2026-12-14, 7d
    Winter break                        :done,    br, 2026-12-21, 14d
    Final documentation                 :         d3, 2027-01-04, 7d
    Final presentation                  :milestone, d4, 2027-01-11, 1d
```

| Week | Milestone | Owner |
|------|-----------|-------|
| W3 | Planning, private repository, README | All |
| W4 | Solution skeleton, `Result<T>`, EF Core, Repository + UoW | Laura |
| W4 | ML.NET compatibility check on `net11.0` | Mario |
| W5 | CreateMember | Ioana |
| W5 | CreateListing, PublishListing | Alexia |
| W5–W6 | Synthetic dataset, FastTree model, baseline fallback | Mario |
| W6 | GetListings, GetListingById | Alexia |
| W7 | ReserveListing, CancelReservation, GetMyReservations | Ioana |
| W7–W8 | Train tool, evaluation and real-sales retraining docs | Mario |
| W8 | **Hard rule:** concurrency token, 409 mapping, concurrency test | Laura |
| W9 | ConfirmSale | Alexia |
| W9 | Lazy reservation expiry | Ioana |
| W10 | SuggestPrice integration, fallback | Alexia |
| W10–W11 | Postman collection and integration tests, each for own slices | Alexia, Ioana, Laura |
| W11 | Retraining on real sales | Mario |
| W12 | Hardening | All |
| — | Winter break (21 Dec – 3 Jan) | — |
| W13 | Final documentation, demo rehearsal | All |
| W14 | **Final presentation** | All |

---

## 12. Development Workflow

- **Branches.** `main` is protected. Work is done on `feature/<slice-name>` branches.
- **Pull Requests.** Every change is merged through a Pull Request approved by at least one other member.
- **Issues.** Each slice is a GitHub Issue assigned to its owner.
- **Definition of Done.** A slice is done when it has:
  - handler, validator and endpoint;
  - unit tests;
  - a Postman request;
  - an approved Pull Request.

---

## 13. Open Decisions

| Topic | Current proposal |
|-------|------------------|
| Reservation duration | 48 hours |
| Maximum active reservations per buyer | 3 |
| Categories | Textbooks, ProblemSets, Laptops, LabEquipment, Other |
| ML.NET on `net11.0` | Verified with `Microsoft.ML` 6.0.0 and `Microsoft.ML.FastTree` 6.0.0 |
| Member account authentication | ASP.NET Core Identity with email confirmation and HttpOnly cookie sessions; listing routes retain their existing `memberId` contract |

---

## 14. Running the Project

**Prerequisites:** .NET 11 SDK, Node.js/npm, and Postman.

1. **Run the API.** From the repository root, run `dotnet run --project src/CampusMarket.Api`. The API listens on `http://localhost:5080`, and every route starts with `/api/v1`. SQLite is the default provider; configure `ConnectionStrings__CampusMarket` to select the database file.
2. **Import the Postman collections.** In Postman, choose **Import** and select all the collection files from the `postman/` folder (`CampusMarket.postman_collection.json`, `CampusMarket.Listings.postman_collection.json` and `CampusMarket.EFCore-SQLite-Demo.postman_collection.json`). Each collection already sets `baseUrl` to `http://localhost:5080`.
3. **Run the requests.** With the API running, open a collection folder and send its requests from top to bottom, because the `Setup` requests create the data the later ones use. To run everything at once, right-click a collection, choose **Run collection** and press **Run**; every request has tests that report pass or fail.
4. **Run the frontend.** In `frontend-react`, run `npm install` once and then `npm run dev`; open `http://localhost:5173`. The React app includes member registration, messaging, seller screens and the price guide at `/#/price-suggestion`.
5. **Configure email locally.** Create a Brevo API key and verify the sender address in Brevo. Set `AuthEmail:ApiKey` and `AuthEmail:SenderEmail` in .NET User Secrets; never put the API key in source control or the React app. Registration and password reset return `503` until the API key and verified sender are configured. For reliable delivery, use a sender on a domain you own and authenticate that domain with Brevo.
6. **Retrain the price model (optional).** The repository already contains a model trained on synthetic data. To regenerate it, run `dotnet run --project tools/CampusMarket.ModelTrainer`; this writes `src/CampusMarket.Api/Models/price-model.zip` and `price-model.metrics.json`. The API loads the model at startup, and falls back to the baseline if the files are missing. See [9. AI Module — SuggestPrice](#9-ai-module--suggestprice) for the real-sales export and evaluation.

### 14.1 Test buyer-seller chat with two accounts locally

The API's `http` development launch profile uses `campusmarket-chat-test.db`, an ignored local SQLite file, so chat testing does not change `campusmarket.db`. If the test database does not exist, the API creates it on startup.

1. Start the API with `dotnet run --project src/CampusMarket.Api`.
2. In `frontend-react`, run `npm install` once and then `npm run dev`; open `http://localhost:5173`.
3. Sign in as the seller in one browser profile and as a different member in another profile. Use **Ask seller** on a listing to start a conversation. Members can open **Messages** to see all conversations; a badge marks unread messages and clears when the conversation is opened. The inbox and conversation refresh every four seconds.

This setup is local to one computer; it does not provide a shared service between teammates' laptops.
