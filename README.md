# SmartSplit — Intelligent Expense Settlement Engine

> **Minimizing debt transfers in groups using graph-based optimization**

[![.NET 8](https://img.shields.io/badge/.NET-8.0-purple)](https://dotnet.microsoft.com/)
[![Angular 18](https://img.shields.io/badge/Angular-18-red)](https://angular.dev/)
[![SignalR](https://img.shields.io/badge/SignalR-Real--Time-blue)](https://learn.microsoft.com/aspnet/core/signalr/)
[![Clean Architecture](https://img.shields.io/badge/Architecture-Clean-green)](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
[![CQRS](https://img.shields.io/badge/Pattern-CQRS-orange)](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs)
[![Event Sourcing](https://img.shields.io/badge/Pattern-Event%20Sourcing-teal)](https://learn.microsoft.com/en-us/azure/architecture/patterns/event-sourcing)

---

## 📖 Documentation

| Document | Description |
|----------|-------------|
| [README.md](README.md) | Project overview, setup, and interview points |
| [ARCHITECTURE.md](docs/ARCHITECTURE.md) | Clean Architecture deep-dive with dependency flow |
| [ALGORITHM.md](docs/ALGORITHM.md) | Debt Simplification Algorithm with proofs and examples |
| [API-DOCUMENTATION.md](docs/API-DOCUMENTATION.md) | Complete API reference with request/response samples |
| [EVENT-SOURCING.md](docs/EVENT-SOURCING.md) | Event Sourcing pattern, audit trail design |
| [REAL-TIME.md](docs/REAL-TIME.md) | SignalR implementation, hub design, client integration |

---

## 🎯 Problem Statement

### The Problem (Why This Exists)

**Scenario**: A group of friends goes on a trip. Different people pay for different things — one pays for the hotel, another for dinner, someone else for activities. At the end, everyone needs to settle up.

**What makes this hard?**

1. **Tracking Complexity**: With N people and M expenses, each potentially split differently (equal, percentage, exact amounts, shares), tracking who owes whom becomes exponentially complex.

2. **Settlement Explosion**: The naive approach to settling debts requires up to `N × (N-1) / 2` individual transfers. For a group of 6 friends, that's up to **15 separate payments**.

3. **No Audit Trail**: Money changed hands, but there's no record of what happened, who paid what, or how debts were calculated.

4. **Split Complexity**: Not all expenses are split equally — rent might be split by room size, dinner by what people ordered, gifts by who participated.

### The Solution (What SmartSplit Does)

SmartSplit solves all of these with:

| Problem | Solution |
|---------|----------|
| Tracking complexity | Automated split calculation engine (Equal/Exact/Percentage/Shares) |
| Settlement explosion | **Greedy Debt Simplification Algorithm** — O(N²) → O(N-1) transfers |
| No audit trail | **Event Sourcing** — immutable log of every financial action |
| Real-time visibility | **SignalR WebSocket** — instant updates when expenses change |
| Multi-platform access | **Angular SPA** + REST API — works on any device |

### Live Example

```
╔═══════════════════════════════════════════════════════════════╗
║  GROUP: Goa Trip 2024 (4 members)                            ║
╠═══════════════════════════════════════════════════════════════╣
║  EXPENSES:                                                    ║
║    • Hotel booking   — ₹8,000  (paid by Rahul, split equal)  ║
║    • Dinner at shack — ₹3,200  (paid by Priya, split equal)  ║
║    • Scuba diving    — ₹6,000  (paid by Amit,  split equal)  ║
║                                                               ║
║  TOTAL: ₹17,200  →  Per person: ₹4,300                       ║
╠═══════════════════════════════════════════════════════════════╣
║  NET BALANCES:                                                ║
║    Rahul:  paid ₹8,000 − owes ₹4,300 = +₹3,700 (gets back)  ║
║    Priya:  paid ₹3,200 − owes ₹4,300 = −₹1,100 (must pay)   ║
║    Amit:   paid ₹6,000 − owes ₹4,300 = +₹1,700 (gets back)  ║
║    Neha:   paid ₹0     − owes ₹4,300 = −₹4,300 (must pay)   ║
╠═══════════════════════════════════════════════════════════════╣
║  WITHOUT SMARTSPLIT: Up to 6 individual transfers             ║
║  WITH SMARTSPLIT: Only 3 optimized transfers:                 ║
║                                                               ║
║    Neha  ──₹3,700──→  Rahul                                  ║
║    Neha  ──₹600────→  Amit                                   ║
║    Priya ──₹1,100──→  Amit                                   ║
║                                                               ║
║  ✅ 50% fewer transfers! All debts cleared!                   ║
╚═══════════════════════════════════════════════════════════════╝
```

---

## 🏗️ Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                    Angular 18 SPA                            │
│    Groups · Expenses · Balances · Settlements · Activity    │
└────────────────────────┬────────────────────────────────────┘
                         │ HTTP REST + WebSocket (SignalR)
┌────────────────────────┴────────────────────────────────────┐
│                     SmartSplit.API                           │
│         Carter Endpoints · SignalR Hub · Swagger             │
├─────────────────────────────────────────────────────────────┤
│                  SmartSplit.Application                      │
│   CQRS (MediatR) · DebtSimplifier · DTOs · Notifications   │
├─────────────────────────────────────────────────────────────┤
│                 SmartSplit.Infrastructure                    │
│        EF Core InMemory · Repository Implementations        │
├─────────────────────────────────────────────────────────────┤
│                    SmartSplit.Domain                         │
│         Entities · Enums · Repository Abstractions          │
└─────────────────────────────────────────────────────────────┘
```

### Clean Architecture — Dependency Flow

```
Domain ← Application ← Infrastructure
                     ← API
```

| Layer | Responsibility | Key Components |
|-------|---------------|----------------|
| **Domain** | Business entities, enums, interfaces | Group, Expense, ExpenseSplit, Settlement, ExpenseEvent, IRepositories |
| **Application** | Business logic, CQRS, algorithms | Commands, Queries, DebtSimplifier, DTOs, INotificationService |
| **Infrastructure** | Data persistence | SmartSplitDbContext, Repository implementations, Seed data |
| **API** | HTTP surface, real-time | Carter endpoints, ExpenseHub, SignalRNotificationService, Program.cs |

> **See [ARCHITECTURE.md](docs/ARCHITECTURE.md)** for detailed dependency diagrams, DI registration, and design decisions.

---

## 🧠 Key Technical Highlights

### 1. Debt Simplification Algorithm — O(N log N)

The core algorithm that makes SmartSplit valuable. Reduces O(N²) transfers to at most N-1.

```csharp
// Greedy approach:
// 1. Calculate net balance per member (paid − owed)
// 2. Separate into debtors (negative) and creditors (positive)
// 3. Sort debtors ascending, creditors descending
// 4. Match largest debtor with largest creditor
// 5. Transfer min(|debtor|, creditor) between them
// 6. Advance pointer for whichever is fully settled
// Result: Minimum number of transfers to clear ALL debts

public static List<SettlementSuggestionDto> Simplify(List<MemberBalanceDto> balances)
```

> **See [ALGORITHM.md](docs/ALGORITHM.md)** for step-by-step walkthrough, complexity analysis, and comparison with brute-force approach.

### 2. CQRS with MediatR

Complete separation of read and write operations:

| Type | Handler | Purpose |
|------|---------|---------|
| Command | `CreateGroupCommand` | Create group with members |
| Command | `CreateExpenseCommand` | Add expense + calculate splits + log event + notify |
| Command | `SettleDebtCommand` | Record payment between members |
| Command | `DeleteExpenseCommand` | Remove expense + log event + notify |
| Query | `GetGroupsQuery` | List all groups |
| Query | `GetGroupByIdQuery` | Single group with members |
| Query | `GetGroupSummaryQuery` | **Dashboard**: balances + algorithm results |
| Query | `GetGroupActivityQuery` | Event-sourced audit log |

### 3. Event Sourcing — Financial Audit Trail

Every mutation produces an immutable event:

```csharp
public class ExpenseEvent : Entity
{
    public Guid GroupId { get; set; }
    public string EventType { get; set; }    // "ExpenseAdded", "ExpenseDeleted", "SettlementMade"
    public string PerformedBy { get; set; }
    public string Description { get; set; }  // Human-readable: "Rahul paid ₹8000 for Hotel"
    public string? EventData { get; set; }   // JSON snapshot for replay
    public DateTime OccurredAt { get; set; }
}
```

> **See [EVENT-SOURCING.md](docs/EVENT-SOURCING.md)** for design rationale and compliance benefits.

### 4. Real-Time Updates — SignalR

```
Client connects → JoinGroup("group-id") → WebSocket channel established
Any expense/settlement change → Server broadcasts to ALL group members instantly
```

Events broadcasted: `ExpenseAdded`, `ExpenseDeleted`, `SettlementMade`, `BalancesUpdated`

> **See [REAL-TIME.md](docs/REAL-TIME.md)** for hub design and Angular integration.

### 5. Split Type Engine

The expense system supports 4 split strategies with full validation:

| Split Type | Logic | Validation |
|------------|-------|------------|
| **Equal** | `amount / memberCount` with rounding correction | Automatic |
| **Exact** | Custom amount per member | Sum must equal total |
| **Percentage** | `amount × (percentage / 100)` per member | Must sum to 100% |
| **Shares** | `amount × (shares / totalShares)` per member | Total shares > 0 |

---

## 🛠️ Tech Stack

| Layer | Technology | Version | Purpose |
|-------|-----------|---------|---------|
| Backend Runtime | .NET / ASP.NET Core | 8.0 | Web API framework |
| Frontend | Angular | 18 | Single Page Application |
| API Routing | Carter | 8.2.1 | Minimal API endpoints |
| CQRS | MediatR | 12.4.1 | Command/Query separation |
| Validation | FluentValidation | 11.9.2 | Request validation |
| ORM | Entity Framework Core | 8.0.11 | Data access (InMemory) |
| Real-Time | SignalR | Built-in | WebSocket communication |
| Mapping | Mapster | 7.4.0 | Object mapping |
| API Docs | Swashbuckle | 6.6.2 | Swagger/OpenAPI |
| Containerization | Docker | Multi-stage | Production deployment |

---

## 🚀 Getting Started

### Prerequisites
- .NET 8 SDK
- Node.js 18+
- npm 9+

### Run Backend API
```bash
cd src/SmartSplit.API
dotnet run --launch-profile http
```
- **API**: http://localhost:5003
- **Swagger UI**: http://localhost:5003/swagger
- **Health Check**: http://localhost:5003/health
- **SignalR Hub**: ws://localhost:5003/hubs/expenses

### Run Angular Frontend
```bash
cd client
npm install
ng serve
```
- **App**: http://localhost:4200

### Run with Docker
```bash
docker-compose up --build
```
- **Full App**: http://localhost:5003 (API + SPA served together)

### Quick Test (cURL)
```bash
# Get all groups (includes seed data)
curl http://localhost:5003/api/groups

# Get optimized settlements for Goa Trip
curl http://localhost:5003/api/settlements/summary/11111111-1111-1111-1111-111111111111

# Create a new expense
curl -X POST http://localhost:5003/api/expenses \
  -H "Content-Type: application/json" \
  -d '{"groupId":"11111111-1111-1111-1111-111111111111","description":"Taxi","amount":1200,"currency":0,"splitType":0,"paidByMemberId":"aaaa1111-1111-1111-1111-111111111111"}'
```

---

## 📡 API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/groups` | List all groups with members |
| GET | `/api/groups/{id}` | Get single group by ID |
| POST | `/api/groups` | Create new group with members |
| DELETE | `/api/groups/{id}` | Delete a group |
| GET | `/api/expenses/group/{groupId}` | List all expenses for a group |
| POST | `/api/expenses` | Add expense (auto-calculates splits) |
| DELETE | `/api/expenses/{id}` | Delete an expense |
| GET | `/api/settlements/summary/{groupId}` | **Net balances + optimized settlement suggestions** |
| POST | `/api/settlements/settle` | Record a real payment between members |
| GET | `/api/settlements/activity/{groupId}` | Full event-sourced activity log |
| GET | `/health` | Health check endpoint |

> **See [API-DOCUMENTATION.md](docs/API-DOCUMENTATION.md)** for complete request/response schemas and example payloads.

---

## 📂 Project Structure

```
SmartSplit/
├── src/
│   ├── SmartSplit.Domain/                    # Zero dependencies
│   │   ├── Common/Entity.cs                  # Base entity (Id, CreatedAt, UpdatedAt)
│   │   ├── Entities/
│   │   │   ├── Group.cs                      # Group aggregate
│   │   │   ├── GroupMember.cs                # Member within a group
│   │   │   ├── Expense.cs                    # Expense with split metadata
│   │   │   ├── ExpenseSplit.cs               # Individual member's share
│   │   │   ├── Settlement.cs                 # Recorded payment
│   │   │   └── ExpenseEvent.cs               # Event sourcing entity
│   │   ├── Enums/Enums.cs                    # SplitType, Currency
│   │   └── Abstractions/IRepositories.cs     # Repository interfaces
│   │
│   ├── SmartSplit.Application/               # Depends on Domain only
│   │   ├── DTOs/DTOs.cs                      # All request/response DTOs
│   │   ├── Services/DebtSimplifier.cs        # ⭐ Core algorithm
│   │   ├── Abstractions/INotificationService.cs
│   │   ├── Groups/
│   │   │   ├── Commands/GroupCommands.cs     # CreateGroup, DeleteGroup
│   │   │   └── Queries/GroupQueries.cs       # GetGroups, GetGroupById
│   │   ├── Expenses/
│   │   │   ├── Commands/ExpenseCommands.cs   # CreateExpense, DeleteExpense
│   │   │   └── Queries/ExpenseQueries.cs     # GetExpensesByGroup
│   │   ├── Settlements/
│   │   │   ├── Commands/SettlementCommands.cs # SettleDebt
│   │   │   └── Queries/SettlementQueries.cs  # GetGroupSummary, GetActivity
│   │   └── DependencyInjection.cs
│   │
│   ├── SmartSplit.Infrastructure/            # Depends on Application
│   │   ├── Data/SmartSplitDbContext.cs       # EF Core + Model config + Seed
│   │   ├── Repositories/Repositories.cs     # All repository implementations
│   │   └── DependencyInjection.cs
│   │
│   └── SmartSplit.API/                       # Depends on Application + Infra
│       ├── Endpoints/
│       │   ├── GroupEndpoints.cs             # /api/groups
│       │   ├── ExpenseEndpoints.cs           # /api/expenses
│       │   └── SettlementEndpoints.cs        # /api/settlements
│       ├── Hubs/ExpenseHub.cs                # SignalR real-time hub
│       ├── Services/SignalRNotificationService.cs
│       └── Program.cs                        # DI, middleware, pipeline
│
├── client/                                   # Angular 18 SPA
│   └── src/app/
│       ├── components/
│       │   ├── group-list/                   # Dashboard — all groups
│       │   └── group-detail/                 # Expenses, balances, settlements
│       ├── services/
│       │   ├── api.service.ts                # HTTP client
│       │   └── signalr.service.ts            # WebSocket client
│       ├── models/models.ts                  # TypeScript interfaces
│       └── environments/                     # API URL configuration
│
├── docs/                                     # 📚 Deep documentation
│   ├── ARCHITECTURE.md
│   ├── ALGORITHM.md
│   ├── API-DOCUMENTATION.md
│   ├── EVENT-SOURCING.md
│   └── REAL-TIME.md
│
├── Dockerfile                                # Multi-stage build
├── docker-compose.yml
├── SmartSplit.sln
└── README.md
```

---

## 🎓 Interview Talking Points

### Architecture & Design
1. **Clean Architecture**: 4-layer strict dependency inversion — Domain has ZERO dependencies, all depend inward
2. **CQRS Pattern**: Commands mutate state + produce events; Queries are pure reads — enables independent scaling
3. **Repository Pattern**: Domain defines interfaces; Infrastructure implements — easily swap EF InMemory for PostgreSQL
4. **Adapter Pattern**: `INotificationService` (Application) → `SignalRNotificationService` (API) — testable abstraction

### Algorithm & Engineering
5. **Debt Simplification**: Greedy O(N log N) algorithm reduces N² potential transfers to N-1 — same approach used by Splitwise
6. **Split Engine**: Supports 4 strategies (Equal/Exact/Percentage/Shares) with validation and rounding correction
7. **Event Sourcing**: Immutable append-only log enables audit trail, compliance, replay, and undo capabilities
8. **Real-Time**: SignalR with group-based broadcasting — clients auto-refresh on any financial change

### Full Stack Ownership
9. **Backend**: .NET 8, Carter Minimal APIs, MediatR, EF Core, SignalR
10. **Frontend**: Angular 18 standalone components, TypeScript strict mode, reactive SignalR integration
11. **DevOps**: Multi-stage Docker build (SDK → Node → Runtime), docker-compose deployment
12. **API Design**: RESTful with Swagger/OpenAPI, global exception handling, health checks

---

## 📊 Seed Data (for demo)

The app includes a pre-seeded **"Goa Trip 2024"** group for instant demo:

| Member | Expense Paid | Per-Person Share | Net Balance |
|--------|-------------|-----------------|-------------|
| Rahul | ₹8,000 (Hotel) | ₹4,300 | **+₹3,700** (gets back) |
| Priya | ₹3,200 (Dinner) | ₹4,300 | **-₹1,100** (owes) |
| Amit | ₹6,000 (Scuba) | ₹4,300 | **+₹1,700** (gets back) |
| Neha | ₹0 | ₹4,300 | **-₹4,300** (owes) |

**Algorithm output**: 3 optimized settlements instead of potential 6 — **50% reduction**

---

## 🔮 Future Enhancements (Planned)

- [ ] PostgreSQL / SQL Server persistence (swap InMemory)
- [ ] Multi-currency support with real-time exchange rates
- [ ] Authentication with JWT + refresh tokens
- [ ] Recurring expenses (rent, subscriptions)
- [ ] Export to PDF / Excel
- [ ] Push notifications (Firebase)
- [ ] CI/CD pipeline (GitHub Actions)

---

## 📝 License

MIT
