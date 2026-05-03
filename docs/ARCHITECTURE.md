# Architecture — SmartSplit

## Overview

SmartSplit follows **Clean Architecture** (Robert C. Martin) with strict dependency inversion. The architecture ensures that business logic (algorithms, rules) is completely independent of frameworks, UI, and data access.

---

## Layer Diagram

```
  ┌────────────────────────────────────────────────────────────┐
  │                         API Layer                           │
  │   Carter Endpoints · SignalR Hub · Program.cs · Swagger    │
  │   ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─  │
  │   Depends on: Application, Infrastructure                  │
  └─────────────────────────────┬──────────────────────────────┘
                                │
  ┌─────────────────────────────┴──────────────────────────────┐
  │                   Infrastructure Layer                      │
  │     EF Core DbContext · Repositories · Seed Data           │
  │   ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─  │
  │   Depends on: Application (implements its interfaces)      │
  └─────────────────────────────┬──────────────────────────────┘
                                │
  ┌─────────────────────────────┴──────────────────────────────┐
  │                    Application Layer                        │
  │   CQRS Handlers · DTOs · DebtSimplifier · Abstractions    │
  │   ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─  │
  │   Depends on: Domain                                       │
  └─────────────────────────────┬──────────────────────────────┘
                                │
  ┌─────────────────────────────┴──────────────────────────────┐
  │                      Domain Layer                           │
  │      Entities · Enums · Repository Interfaces              │
  │   ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─  │
  │   Depends on: NOTHING                                      │
  └────────────────────────────────────────────────────────────┘
```

---

## Domain Layer — `SmartSplit.Domain`

**Dependencies**: None (pure C# library)

### Entities

| Entity | Purpose | Key Properties |
|--------|---------|---------------|
| `Entity` (base) | Common properties | Id, CreatedAt, UpdatedAt |
| `Group` | Expense group aggregate | Name, Description, CreatedBy, Members, Expenses |
| `GroupMember` | Person in a group | Name, Email, GroupId |
| `Expense` | A shared expense | Amount, Currency, SplitType, PaidByMemberId, Splits |
| `ExpenseSplit` | One member's share | MemberId, OwedAmount, Percentage, ShareValue |
| `Settlement` | Recorded payment | FromMemberId, ToMemberId, Amount, IsSettled |
| `ExpenseEvent` | Immutable audit event | EventType, PerformedBy, Description, EventData |

### Enums

```csharp
public enum SplitType { Equal, Exact, Percentage, Shares }
public enum Currency { INR, USD, EUR, GBP }
```

### Repository Interfaces (Abstractions)

```csharp
public interface IGroupRepository
{
    Task<Group?> GetByIdWithMembersAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Group>> GetAllAsync(CancellationToken ct);
    Task<Group> CreateAsync(Group group, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public interface IExpenseRepository { ... }
public interface ISettlementRepository { ... }
public interface IExpenseEventRepository { ... }
```

**Design Decision**: Interfaces live in Domain because they define *what* operations the business needs — not *how* they're implemented.

---

## Application Layer — `SmartSplit.Application`

**Dependencies**: Domain only

### CQRS Structure

```
Application/
├── Groups/
│   ├── Commands/GroupCommands.cs       # CreateGroupCommand, DeleteGroupCommand
│   └── Queries/GroupQueries.cs         # GetGroupsQuery, GetGroupByIdQuery
├── Expenses/
│   ├── Commands/ExpenseCommands.cs     # CreateExpenseCommand, DeleteExpenseCommand
│   └── Queries/ExpenseQueries.cs       # GetExpensesByGroupQuery
├── Settlements/
│   ├── Commands/SettlementCommands.cs  # SettleDebtCommand
│   └── Queries/SettlementQueries.cs    # GetGroupSummaryQuery, GetGroupActivityQuery
├── Services/DebtSimplifier.cs          # ⭐ Core algorithm
├── Abstractions/INotificationService.cs
├── DTOs/DTOs.cs
└── DependencyInjection.cs
```

### Key Design Decisions

1. **MediatR for CQRS**: Each handler has a single responsibility. Commands change state; Queries read state.
2. **INotificationService abstraction**: Application defines the contract; API layer provides SignalR implementation. This means the algorithm doesn't know about SignalR.
3. **DTOs are records**: Immutable, value-equality, minimal boilerplate.

### Dependency Injection Registration

```csharp
public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        return services;
    }
}
```

---

## Infrastructure Layer — `SmartSplit.Infrastructure`

**Dependencies**: Application (to implement repository interfaces)

### Components

| Component | Purpose |
|-----------|---------|
| `SmartSplitDbContext` | EF Core InMemory context with model configuration |
| `GroupRepository` | Implements `IGroupRepository` |
| `ExpenseRepository` | Implements `IExpenseRepository` |
| `SettlementRepository` | Implements `ISettlementRepository` |
| `ExpenseEventRepository` | Implements `IExpenseEventRepository` |

### Seed Data

The DbContext seeds a "Goa Trip 2024" group with 4 members and 3 expenses on `EnsureCreated()` — enables instant demo without setup.

### Why InMemory?

- **For this project**: Demonstrates architecture without requiring external DB setup
- **Production swap**: Change one line in `DependencyInjection.cs` to use `UseSqlServer()` or `UseNpgsql()`
- **Same repository interface** — application code doesn't change

---

## API Layer — `SmartSplit.API`

**Dependencies**: Application + Infrastructure

### Components

| Component | Purpose |
|-----------|---------|
| `GroupEndpoints.cs` | CRUD for groups (Carter module) |
| `ExpenseEndpoints.cs` | CRUD for expenses (Carter module) |
| `SettlementEndpoints.cs` | Summary + settle + activity |
| `ExpenseHub.cs` | SignalR hub for real-time |
| `SignalRNotificationService.cs` | Implements `INotificationService` |
| `Program.cs` | DI composition root + middleware pipeline |

### Middleware Pipeline Order

```csharp
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();
app.UseDefaultFiles();      // Serve index.html for SPA
app.UseStaticFiles();       // Serve Angular build from wwwroot
// Global exception handler (try/catch middleware)
app.MapCarter();            // REST endpoints
app.MapHub<ExpenseHub>();   // SignalR WebSocket
app.MapFallbackToFile();    // Angular SPA routing fallback
```

---

## Design Patterns Used

| Pattern | Where Applied | Benefit |
|---------|--------------|---------|
| **Repository** | Domain interfaces → Infrastructure implementations | Swap data layer without touching business logic |
| **Mediator** | MediatR for all commands/queries | Decoupled handlers, single responsibility |
| **CQRS** | Separate command and query handlers | Independent scaling, simpler handlers |
| **Adapter** | INotificationService → SignalRNotificationService | Testable, framework-agnostic notifications |
| **Event Sourcing** | ExpenseEvent entity | Audit trail, replay, undo capability |
| **Dependency Inversion** | All layers depend inward toward Domain | Testability, maintainability |

---

## Why Clean Architecture for This Project?

1. **Interview Signal**: Shows understanding of enterprise-grade architecture
2. **Testability**: Can unit-test DebtSimplifier without any framework dependencies
3. **Flexibility**: Swap InMemory → PostgreSQL in minutes without touching API or Application layers
4. **Scalability**: CQRS enables separate read/write databases in future
5. **Maintainability**: Each layer has clear boundaries and responsibilities
