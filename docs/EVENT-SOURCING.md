# Event Sourcing — SmartSplit

## What is Event Sourcing?

Instead of storing only the **current state** of data, event sourcing stores the **complete history of changes** as an append-only sequence of events. The current state can be derived by replaying all events.

---

## Why Event Sourcing in a Financial App?

| Concern | Traditional CRUD | Event Sourcing (SmartSplit) |
|---------|-----------------|---------------------------|
| Audit trail | Lost on UPDATE/DELETE | ✅ Complete history preserved |
| "Who did what?" | Unknown after mutation | ✅ Every action has an actor |
| Compliance | Need separate logging | ✅ Built into the data model |
| Undo operations | Complex rollback logic | ✅ Replay events minus the undone one |
| Activity feed | Build separately | ✅ Events ARE the activity feed |
| Debugging | Inspect current state only | ✅ Replay step-by-step |

---

## Implementation in SmartSplit

### Event Entity

```csharp
public class ExpenseEvent : Entity
{
    public Guid GroupId { get; set; }           // Which group
    public string EventType { get; set; }       // "ExpenseAdded", "ExpenseDeleted", "SettlementMade"
    public string PerformedBy { get; set; }     // Who did it (member name)
    public string Description { get; set; }     // Human-readable: "Rahul paid ₹8000 for Hotel"
    public string? EventData { get; set; }      // JSON snapshot of the full request
    public DateTime OccurredAt { get; set; }    // When it happened (UTC)
}
```

### Event Types

| EventType | Triggered By | Example Description |
|-----------|-------------|---------------------|
| `ExpenseAdded` | POST /api/expenses | "Rahul paid ₹8000 for \"Hotel booking\"" |
| `ExpenseDeleted` | DELETE /api/expenses/{id} | "Expense \"Hotel booking\" (₹8000) was deleted" |
| `SettlementMade` | POST /api/settlements/settle | "Neha paid ₹3700 to Rahul" |

---

## How Events are Created

### On Expense Creation

```csharp
// Inside CreateExpenseHandler (CQRS command)
await eventRepo.AddAsync(new ExpenseEvent
{
    GroupId = req.GroupId,
    EventType = "ExpenseAdded",
    PerformedBy = paidBy.Name,
    Description = $"{paidBy.Name} paid ₹{req.Amount} for \"{req.Description}\"",
    EventData = JsonSerializer.Serialize(req),   // Full request snapshot
    OccurredAt = DateTime.UtcNow
}, ct);
```

### On Expense Deletion

```csharp
// Inside DeleteExpenseHandler
await eventRepo.AddAsync(new ExpenseEvent
{
    GroupId = expense.GroupId,
    EventType = "ExpenseDeleted",
    PerformedBy = "System",
    Description = $"Expense \"{expense.Description}\" (₹{expense.Amount}) was deleted",
    OccurredAt = DateTime.UtcNow
}, ct);
```

### On Settlement

```csharp
// Inside SettleDebtHandler
await eventRepo.AddAsync(new ExpenseEvent
{
    GroupId = req.GroupId,
    EventType = "SettlementMade",
    PerformedBy = from.Name,
    Description = $"{from.Name} paid ₹{req.Amount} to {to.Name}",
    OccurredAt = DateTime.UtcNow
}, ct);
```

---

## Querying the Event Log

The `GetGroupActivityQuery` returns all events for a group, ordered by most recent first:

```csharp
public record GetGroupActivityQuery(Guid GroupId) : IRequest<IReadOnlyList<ExpenseEventDto>>;
```

**API Endpoint**: `GET /api/settlements/activity/{groupId}`

**Example Response**:
```json
[
  {
    "id": "e600bfc0-285d-48f6-899c-bcd2677d44f8",
    "eventType": "ExpenseAdded",
    "performedBy": "Vishva",
    "description": "Vishva paid ₹900 for \"Cab fare\"",
    "occurredAt": "2026-05-03T05:17:50Z"
  },
  {
    "id": "a1234567-...",
    "eventType": "SettlementMade",
    "performedBy": "Rohan",
    "description": "Rohan paid ₹300 to Vishva",
    "occurredAt": "2026-05-03T05:20:00Z"
  }
]
```

---

## Event Sourcing vs. Traditional Logging

| Aspect | Application Logging | Event Sourcing (SmartSplit) |
|--------|--------------------|-----------------------------|
| Storage | Log files / external service | Same database as entities |
| Schema | Unstructured text | Typed entity with GroupId, Actor, etc. |
| Query | grep/search | Standard DB queries (by group, by type, by date) |
| Part of business logic | No (afterthought) | Yes (first-class domain concept) |
| UI integration | Requires separate dashboard | Directly powers Activity tab |

---

## Benefits for Interview Discussion

1. **Financial Compliance**: In fintech, you MUST be able to answer "who changed what, when?" — events provide this natively.

2. **Temporal Queries**: "What were the balances on Dec 15?" → Replay events up to that date.

3. **Conflict Resolution**: If two people add expenses at the same time, events capture both — no lost updates.

4. **Debugging**: Instead of guessing why a balance is wrong, replay all events step by step.

5. **Scalability**: Events are append-only → no locks, no contention, write-optimized.

---

## Architecture Diagram

```
┌──────────────────────┐
│  Command Handler     │
│  (CreateExpense)     │
└──────────┬───────────┘
           │
           ├──→ 1. Persist Expense to DB
           │
           ├──→ 2. Append ExpenseEvent (immutable)
           │
           └──→ 3. Broadcast via SignalR
                    │
                    ▼
┌──────────────────────────────────┐
│  Event Store (ExpenseEvent table) │
│                                    │
│  ┌─────────────────────────┐      │
│  │ ExpenseAdded  │ Rahul   │      │
│  │ Dec 15        │ ₹8000   │      │
│  ├─────────────────────────┤      │
│  │ ExpenseAdded  │ Priya   │      │
│  │ Dec 16        │ ₹3200   │      │
│  ├─────────────────────────┤      │
│  │ ExpenseAdded  │ Amit    │      │
│  │ Dec 17        │ ₹6000   │      │
│  ├─────────────────────────┤      │
│  │ SettlementMade│ Neha    │      │
│  │ Dec 20        │ ₹3700   │      │
│  └─────────────────────────┘      │
│                                    │
│  → Append-only, never modified    │
│  → Queryable by group/type/date   │
└──────────────────────────────────┘
```

---

## Future Extensions

With events in place, we could easily add:

- **Undo**: Mark an event as "reverted" and recalculate state
- **Event Replay**: Rebuild all balances from scratch for data integrity verification
- **Notifications**: Send email/push when specific event types occur
- **Analytics**: "Most active spender", "Average expense amount", trends over time
- **Conflict Detection**: If two users simultaneously modify, events capture both — merge strategy can decide
