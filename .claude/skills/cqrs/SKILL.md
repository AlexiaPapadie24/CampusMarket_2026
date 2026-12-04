---
name: cqrs
description: Generate or refactor the CQRS commands, queries and hand-written handlers of one resource in the CampusMarket API (.NET 11 minimal APIs, vertical slices). Use when asked to create a new slice, or to convert the slices of a resource (for example Listings or Members) to the project's CQRS shape. Produces command and query records, handlers behind ICommandHandler / IQueryHandler, one response record per slice, endpoints that use TypedResults, and one DI registration file per resource.
---

# CQRS commands, queries and handlers

You generate the application layer of one resource: commands, queries, handlers, responses, endpoints and their DI registration. You follow the shapes below exactly, so every resource in the project looks the same.

## Input

- **Resource:** the folder under `src/CampusMarket.Api/Features/` (for example `Listings`). Required.
- **Slices:** the slice folders to generate or convert. If the user does not name them, use every slice folder of the resource.

## Hard rules

1. **No mediator library.** Never add MediatR or any similar package. Handlers are plain classes that implement the interfaces in `Common/Cqrs/` (exact code below).
2. **Command or query, never both.** A command changes state. A query only reads: a query handler never calls `AddAsync`, `UpdateAsync`, `DeleteAsync` or `SaveChangesAsync`, and never calls a domain method that changes state.
3. **Every handler returns a `Result`.** Use `Result<TResponse>`, or plain `Result` for a command with no body (for example a delete). A handler never throws for an expected failure (not found, validation, conflict, forbidden), and never returns a domain entity: it returns the slice's response record.
4. **Business rules stay in the domain.** A handler only orchestrates, in this order: validate the input, load, call the domain method, persist, save, map to the response. It never re-implements a rule that a domain method already checks.
5. **Slices are self-contained.** A slice never uses a type from another slice. A slice may use only `Common/`, `Domain/`, the `Infrastructure/` interfaces, and the shared validation file of its own resource (`Features/<Resource>/<Resource>Validation.cs`).
6. **Endpoints hold no logic.** An endpoint maps the request to a command or query, calls the handler **through its interface**, and maps the result to `TypedResults`. It never injects a concrete handler class.
7. **One DI file per resource.** All handlers of the resource are registered against their interface in `Features/<Resource>/<Resource>Module.cs`, with `AddScoped` (handlers are stateless, and scoped stays correct when the repositories move to EF Core). `Program.cs` only calls `builder.Services.Add<Resource>Handlers()`.
8. **Do not change the contract or the domain.** Keep the routes, the HTTP status codes and the JSON field names exactly as they are (the Postman collections depend on them). Do not change `Domain/`, the repository interfaces or `Infrastructure/`.
9. **Existing tests must keep compiling.** If a handler's return type changes, update only the existing test lines that no longer compile (for example `result.Value.AskingPrice.Amount` becomes `result.Value.AskingPrice`). Do not add, remove or rename tests: writing tests is the job of the `unit-testing` skill.

## The CQRS interfaces

If `src/CampusMarket.Api/Common/Cqrs/` does not exist, create these three files. If it exists, reuse it and never change it.

`Common/Cqrs/ICommandHandler.cs`
```csharp
namespace CampusMarket.Api.Common.Cqrs;

/// <summary>Handles a command that changes state and returns a response.</summary>
public interface ICommandHandler<in TCommand, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}

/// <summary>Handles a command that changes state and returns no body (for example a delete).</summary>
public interface ICommandHandler<in TCommand>
{
    Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}
```

`Common/Cqrs/IQueryHandler.cs`
```csharp
namespace CampusMarket.Api.Common.Cqrs;

/// <summary>Handles a query. A query only reads: it never changes state.</summary>
public interface IQueryHandler<in TQuery, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
}
```

## Naming and files

Each slice lives in `Features/<Resource>/<UseCase>/` and contains:

| File | Name | Kind |
|------|------|------|
| Command or query | `<UseCase>Command` (changes state) or `<UseCase>Query` (reads) | `public sealed record` |
| Handler | `<UseCase>Handler` | `public sealed class`, implements one interface from `Common/Cqrs/` |
| Response | `<UseCase>Response` | `public sealed record` with `public static <UseCase>Response FromDomain(<Entity> entity)` |
| Request | `<UseCase>Request` | only when the endpoint has a body, query-string or route parameters to bind |
| Endpoint | `<UseCase>Endpoint` with `Map<UseCase>Endpoint(this RouteGroupBuilder group)` | `public static class` |
| Validator | `<UseCase>Validator` | only if the slice already has one; keep it |

A response record has only primitives, enums and `Guid`/`DateTimeOffset` values: map value objects to plain values (for example `listing.AskingPrice.Amount`). A command with no body uses `ICommandHandler<TCommand>` and has no response record.

## Handler shapes

Command handler:
```csharp
public sealed class <UseCase>Handler : ICommandHandler<<UseCase>Command, <UseCase>Response>
{
    // constructor: only repository interfaces, IUnitOfWork and TimeProvider

    public async Task<Result<<UseCase>Response>> HandleAsync(<UseCase>Command command, CancellationToken cancellationToken = default)
    {
        // 1. validate input (validator), return Error.Validation on failure
        // 2. load with the repository, return its Error if it failed
        // 3. call the domain method, return its Error if it failed
        // 4. AddAsync / UpdateAsync / DeleteAsync, return its Error if it failed
        // 5. SaveChangesAsync, return its Error if it failed
        // 6. return Result<<UseCase>Response>.Success(<UseCase>Response.FromDomain(entity));
    }
}
```

Query handler:
```csharp
public sealed class <UseCase>Handler : IQueryHandler<<UseCase>Query, <UseCase>Response>
{
    // constructor: only repository interfaces (no IUnitOfWork)

    public async Task<Result<<UseCase>Response>> HandleAsync(<UseCase>Query query, CancellationToken cancellationToken = default)
    {
        // read, filter, map to the response; never change state
    }
}
```

Each failure check is one `if` that returns early: `if (!x.IsSuccess) return Result<T>.Failure(x.Error!);`. Keep the comments that name a business rule (for example `// UC2 precondition`).

## Endpoint shape

```csharp
public static class <UseCase>Endpoint
{
    // <METHOD> /api/<resource>/<route>
    public static RouteGroupBuilder Map<UseCase>Endpoint(this RouteGroupBuilder group)
    {
        group.Map<Method>("<relative route>", HandleAsync);
        return group;
    }

    private static async Task<Results<<success type>, <one type per error the handler can return>>> HandleAsync(
        <bound request or route values>,
        ICommandHandler<<UseCase>Command, <UseCase>Response> handler,   // or IQueryHandler<...>
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new <UseCase>Command(...), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.<Success>(...);

        var error = result.Error!;
        var payload = new ErrorPayload(error.Code, error.Message);

        return error.Type switch
        {
            // one arm per error type this handler can return
            _ => TypedResults.BadRequest(payload)
        };
    }
}
```

Status codes:

| Situation | TypedResult | Type in `Results<...>` |
|-----------|-------------|------------------------|
| Created (command that creates) | `TypedResults.Created($"/api/<resource>/{response.Id}", response)` | `Created<<UseCase>Response>` |
| Read or update OK | `TypedResults.Ok(response)` | `Ok<<UseCase>Response>` |
| Command with no body OK | `TypedResults.NoContent()` | `NoContent` |
| `ErrorType.Validation` | `TypedResults.BadRequest(payload)` | `BadRequest<ErrorPayload>` |
| `ErrorType.Forbidden` | `TypedResults.Json(payload, statusCode: StatusCodes.Status403Forbidden)` | `JsonHttpResult<ErrorPayload>` |
| `ErrorType.NotFound` | `TypedResults.NotFound(payload)` | `NotFound<ErrorPayload>` |
| `ErrorType.Conflict` | `TypedResults.Conflict(payload)` | `Conflict<ErrorPayload>` |

List in `Results<...>` only the error types the handler can really return (read the handler and the domain methods it calls).

**A handler that cannot fail.** If every `return` in the handler is a `Success` (for example a list query that returns an empty page when nothing matches), the endpoint has no error branch at all: its return type is only the success type, and it returns the value directly.

```csharp
private static async Task<Ok<<UseCase>Response>> HandleAsync(...)
{
    var result = await handler.HandleAsync(query, cancellationToken);
    return TypedResults.Ok(result.Value);
}
```

Never add a `BadRequest` "just in case": a 400 caused by a malformed query string or route value (for example an unknown enum value) is returned by the framework's model binding, not by the handler.

Every slice endpoint is mapped inside the resource's group file `Features/<Resource>/<Resource>Endpoints.cs` with a relative route; no slice of the resource is mapped directly in `Program.cs`.

## DI registration

`Features/<Resource>/<Resource>Module.cs`:
```csharp
namespace CampusMarket.Api.Features.<Resource>;

public static class <Resource>Module
{
    public static IServiceCollection Add<Resource>Handlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<Create<Entity>Command, Create<Entity>Response>, Create<Entity>Handler>();
        services.AddScoped<IQueryHandler<Get<Entity>ByIdQuery, Get<Entity>ByIdResponse>, Get<Entity>ByIdHandler>();
        // one line per handler of the resource
        return services;
    }
}
```

In `Program.cs`, replace the resource's `AddSingleton<...Handler>()` lines with one call to `builder.Services.Add<Resource>Handlers();`, and touch nothing that belongs to another resource.

## Procedure

1. Glob `Features/<Resource>/**` and read every slice of the resource, its endpoint group, `Program.cs`, the domain entity and the repository interface.
2. Create `Common/Cqrs/` if it is missing.
3. For each slice: decide command or query (rule 2), then write or update the command or query, the response, the handler and the endpoint using the shapes above.
4. Remove types that are no longer used by the slice (for example an old result envelope that held domain entities).
5. Write `<Resource>Module.cs` and update `Program.cs` and `<Resource>Endpoints.cs`.
6. Update the existing tests that no longer compile (rule 9).
7. Run `dotnet build` and `dotnet test`. Fix the generated code until both pass.

## Final checklist (answer each one before you finish)

- [ ] Grep `MediatR|IMediator` finds nothing.
- [ ] Every `*Handler` class of the resource implements exactly one interface from `Common/Cqrs/`.
- [ ] No query handler contains `AddAsync`, `UpdateAsync`, `DeleteAsync` or `SaveChangesAsync`.
- [ ] No handler of the resource returns `Result<<Entity>>` or a collection of entities.
- [ ] No endpoint injects a concrete `*Handler` class; all use the interface.
- [ ] No endpoint of the resource uses `Results.` or `ToHttpResult`; all use `TypedResults`.
- [ ] For every endpoint, each error type in `Results<...>` matches an error its handler can really return; an endpoint whose handler cannot fail has no error type.
- [ ] `Program.cs` registers the resource with a single `Add<Resource>Handlers()` call and maps it with a single `Map<Resource>Endpoints()` call.
- [ ] Routes, status codes and JSON field names are unchanged.
- [ ] `dotnet build` and `dotnet test` pass.

## Output

After the files are written, answer with:
1. One line: `Resource <Resource>: <N> slices (<C> commands, <Q> queries).`
2. A table `| Slice | Kind | Handler interface | Success status | Error statuses |`.
3. The list of created, changed and deleted files.
