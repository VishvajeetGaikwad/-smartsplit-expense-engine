# Real-Time Communication — SmartSplit

## Overview

SmartSplit uses **ASP.NET Core SignalR** to provide real-time updates to all connected clients. When any member adds an expense, deletes one, or records a settlement, all other group members see the change instantly without refreshing.

---

## Why Real-Time for Expense Splitting?

| Scenario | Without Real-Time | With SignalR |
|----------|------------------|--------------|
| Friend adds expense during trip | You don't see it until page refresh | Appears instantly |
| Someone settles a debt | Dashboard shows stale data | Balances update live |
| Multiple people adding expenses | Race conditions, confusion | Everyone sees everything in real-time |
| Group settling up together | "Did you pay?" phone calls | Live confirmation on screen |

---

## Architecture

```
┌──────────────────────────────────────────────────────────┐
│                    Angular Client                          │
│                                                           │
│  SignalRService ──WebSocket──→ /hubs/expenses              │
│       │                                                   │
│       ├── on("ExpenseAdded") → refresh expense list       │
│       ├── on("ExpenseDeleted") → remove from UI           │
│       ├── on("SettlementMade") → update balances          │
│       └── on("BalancesUpdated") → refresh dashboard       │
└──────────────────────────────────────────────────────────┘
                           │
                    WebSocket / SSE / LongPolling
                           │
┌──────────────────────────┴───────────────────────────────┐
│                    ExpenseHub (Server)                     │
│                                                           │
│  Groups:                                                  │
│    group-11111111 → [ConnectionA, ConnectionB, ...]       │
│    group-22222222 → [ConnectionC, ConnectionD, ...]       │
│                                                           │
│  Methods:                                                 │
│    JoinGroup(groupId) → Add to SignalR Group              │
│    LeaveGroup(groupId) → Remove from SignalR Group        │
└──────────────────────────────────────────────────────────┘
                           │
                    INotificationService
                           │
┌──────────────────────────┴───────────────────────────────┐
│              SignalRNotificationService                    │
│                                                           │
│  Called by CQRS Command Handlers after mutations:         │
│    NotifyExpenseAdded(groupId, ...) → broadcast           │
│    NotifyExpenseDeleted(groupId, ...) → broadcast         │
│    NotifySettlementMade(groupId, ...) → broadcast         │
│    NotifyBalancesUpdated(groupId, ...) → broadcast        │
└──────────────────────────────────────────────────────────┘
```

---

## Server Implementation

### Hub — `ExpenseHub.cs`

```csharp
public class ExpenseHub : Hub
{
    // Client subscribes to a group's updates
    public async Task JoinGroup(string groupId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, groupId);
        await Clients.Caller.SendAsync("JoinedGroup", groupId);
    }

    // Client unsubscribes
    public async Task LeaveGroup(string groupId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupId);
        await Clients.Caller.SendAsync("LeftGroup", groupId);
    }

    public override async Task OnConnectedAsync()
    {
        await Clients.Caller.SendAsync("Connected", Context.ConnectionId);
        await base.OnConnectedAsync();
    }
}
```

### Abstraction — `INotificationService.cs`

```csharp
// Lives in Application layer (no SignalR dependency!)
public interface INotificationService
{
    Task NotifyExpenseAdded(Guid groupId, string description, decimal amount, string paidBy);
    Task NotifyExpenseDeleted(Guid groupId, Guid expenseId, string description);
    Task NotifySettlementMade(Guid groupId, string fromMember, string toMember, decimal amount);
    Task NotifyBalancesUpdated(Guid groupId, object balanceSummary);
}
```

### Implementation — `SignalRNotificationService.cs`

```csharp
public class SignalRNotificationService(IHubContext<ExpenseHub> hubContext) : INotificationService
{
    public async Task NotifyExpenseAdded(Guid groupId, string description, decimal amount, string paidBy)
    {
        await hubContext.Clients.Group(groupId.ToString()).SendAsync("ExpenseAdded", new
        {
            GroupId = groupId,
            Description = description,
            Amount = amount,
            PaidBy = paidBy,
            Timestamp = DateTime.UtcNow
        });
    }
    // ... other methods follow same pattern
}
```

---

## Client Implementation (Angular)

### SignalR Service — `signalr.service.ts`

```typescript
@Injectable({ providedIn: 'root' })
export class SignalRService {
  private hubConnection!: signalR.HubConnection;
  private eventSubject = new Subject<RealTimeEvent>();
  events$ = this.eventSubject.asObservable();

  start(): void {
    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(environment.hubUrl)
      .withAutomaticReconnect()
      .build();

    this.registerHandlers();
    this.hubConnection.start();
  }

  joinGroup(groupId: string): void {
    this.hubConnection.invoke('JoinGroup', groupId);
  }

  leaveGroup(groupId: string): void {
    this.hubConnection.invoke('LeaveGroup', groupId);
  }

  private registerHandlers(): void {
    ['ExpenseAdded', 'ExpenseDeleted', 'SettlementMade', 'BalancesUpdated']
      .forEach(eventType => {
        this.hubConnection.on(eventType, (data) => {
          this.ngZone.run(() => {
            this.eventSubject.next({ type: eventType, data });
          });
        });
      });
  }
}
```

### Component Integration — `group-detail.component.ts`

```typescript
ngOnInit(): void {
  this.signalR.joinGroup(this.groupId);
  
  this.sub = this.signalR.events$.subscribe(event => {
    // Show notification toast
    this.realtimeNotification = `${event.type}: ${event.data}`;
    
    // Auto-refresh relevant data
    this.loadExpenses(this.groupId);
    if (this.activeTab === 'balances') this.loadSummary();
    if (this.activeTab === 'activity') this.loadActivity();
  });
}

ngOnDestroy(): void {
  this.signalR.leaveGroup(this.groupId);
  this.sub.unsubscribe();
}
```

---

## Transport Negotiation

SignalR automatically negotiates the best transport:

| Transport | Priority | Use Case |
|-----------|----------|----------|
| **WebSocket** | 1st (preferred) | Full-duplex, lowest latency |
| **Server-Sent Events** | 2nd | Server→Client only, HTTP/2 compatible |
| **Long Polling** | 3rd (fallback) | Works through all proxies/firewalls |

**Negotiation endpoint**: `POST /hubs/expenses/negotiate?negotiateVersion=1`

Response confirms available transports:
```json
{
  "negotiateVersion": 1,
  "connectionId": "abc123",
  "availableTransports": [
    { "transport": "WebSockets", "transferFormats": ["Text", "Binary"] },
    { "transport": "ServerSentEvents", "transferFormats": ["Text"] },
    { "transport": "LongPolling", "transferFormats": ["Text", "Binary"] }
  ]
}
```

---

## CORS Configuration for SignalR

SignalR with WebSockets requires credentials (cookies/tokens), which conflicts with `AllowAnyOrigin`. We use a dedicated CORS policy:

```csharp
builder.Services.AddCors(options =>
{
    // Standard REST API — allows any origin
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
    
    // SignalR — must allow credentials (no AllowAnyOrigin allowed)
    options.AddPolicy("SignalR", policy =>
        policy.AllowAnyMethod().AllowAnyHeader()
              .SetIsOriginAllowed(_ => true)
              .AllowCredentials());
});

// Applied specifically to the hub endpoint
app.MapHub<ExpenseHub>("/hubs/expenses").RequireCors("SignalR");
```

---

## Design Pattern: Adapter

The real-time notification follows the **Adapter Pattern**:

```
Application Layer:
  INotificationService (interface) ← knows nothing about SignalR

API Layer:
  SignalRNotificationService (class) ← implements interface using IHubContext
```

**Benefits**:
1. Application layer is testable without SignalR (mock the interface)
2. Can swap to different real-time tech (WebSocket API, Firebase, etc.) without touching business logic
3. Clean Architecture boundary respected

---

## Sequence Diagram — Expense Added Flow

```
Client A          Server              Client B (same group)
   │                │                        │
   │  POST /api/expenses                     │
   │──────────────►│                         │
   │               │ 1. Save expense         │
   │               │ 2. Log event            │
   │               │ 3. Notify via hub       │
   │               │────────────────────────►│
   │               │  "ExpenseAdded" event   │
   │◄──────────────│                         │
   │  201 Created  │                         │
   │               │                         │
   │               │     Client B auto-      │
   │               │     refreshes UI        │
```

---

## Interview Talking Points

1. **Why not polling?** — Polling wastes bandwidth and adds latency (seconds delay). WebSocket is bidirectional and instant.

2. **Group-based broadcasting** — Only members of the relevant group receive updates (privacy + efficiency).

3. **NgZone integration** — SignalR callbacks happen outside Angular's change detection. We use `NgZone.run()` to trigger UI updates.

4. **Automatic reconnection** — `.withAutomaticReconnect()` handles network drops gracefully.

5. **Clean Architecture compliance** — Application layer doesn't reference `Microsoft.AspNetCore.SignalR`. It only knows `INotificationService`.
