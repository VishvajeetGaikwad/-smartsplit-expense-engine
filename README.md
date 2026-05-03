# SmartSplit — Intelligent Expense Settlement Engine

> **Minimizing debt transfers in groups using graph-based optimization**

[![.NET 8](https://img.shields.io/badge/.NET-8.0-purple)](https://dotnet.microsoft.com/)
[![Angular 18](https://img.shields.io/badge/Angular-18-red)](https://angular.dev/)
[![SignalR](https://img.shields.io/badge/SignalR-Real--Time-blue)](https://learn.microsoft.com/aspnet/core/signalr/)
[![Clean Architecture](https://img.shields.io/badge/Architecture-Clean-green)](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)

---

## 🎯 Problem Statement

**Real-world problem**: When groups of friends split expenses (trips, dinners, rent), the naive approach requires O(N²) individual transfers. For a group of 5 people, this could mean up to 20 separate payments.

**SmartSplit solves this** by:
1. Computing net balances for each member (what they paid vs. what they owe)
2. Running a **Greedy Debt Simplification Algorithm** that minimizes total transfers
3. Reducing O(N²) payments to at most **N-1 transfers** — often fewer

### Example
```
Group: Goa Trip 2024 (4 members)
Expenses: Hotel ₹8000 (Rahul), Dinner ₹3200 (Priya), Scuba ₹6000 (Amit)
Total: ₹17,200 → ₹4,300 per person

Without SmartSplit: Up to 6 transfers needed
With SmartSplit: Only 3 optimized transfers:
  Neha → Rahul: ₹3,700
  Neha → Amit: ₹600
  Priya → Amit: ₹1,100
```

---

## 🏗️ Architecture

```
┌─────────────────────────────────────────────────────────┐
│                    Angular 18 SPA                        │
│  (Groups · Expenses · Balances · Settlements · Activity)│
└────────────────────────┬────────────────────────────────┘
                         │ HTTP + WebSocket (SignalR)
┌────────────────────────┴────────────────────────────────┐
│                  SmartSplit.API                          │
│           Carter Endpoints · SignalR Hub                 │
├─────────────────────────────────────────────────────────┤
│               SmartSplit.Application                    │
│     CQRS (MediatR) · DebtSimplifier · DTOs             │
├─────────────────────────────────────────────────────────┤
│              SmartSplit.Infrastructure                   │
│         EF Core · Repositories · DbContext              │
├─────────────────────────────────────────────────────────┤
│                 SmartSplit.Domain                        │
│        Entities · Enums · Abstractions                  │
└─────────────────────────────────────────────────────────┘
```

### Clean Architecture Layers

| Layer | Responsibility | Dependencies |
|-------|---------------|--------------|
| **Domain** | Entities, Enums, Repository Interfaces | None |
| **Application** | CQRS Commands/Queries, Business Logic, DTOs | Domain |
| **Infrastructure** | EF Core, Repository Implementations | Application |
| **API** | HTTP Endpoints, SignalR Hub, DI Registration | Application, Infrastructure |

---

## 🧠 Key Algorithms & Patterns

### 1. Debt Simplification Algorithm (O(N log N))

```csharp
// Greedy approach: Sort debtors & creditors by amount
// Match largest debtor with largest creditor
// Settle the minimum of the two amounts
// Repeat until all balanced → Minimizes total number of transfers

public List<SettlementSuggestion> Simplify(Dictionary<Guid, decimal> netBalances)
{
    var debtors = netBalances.Where(x => x.Value < 0).OrderBy(x => x.Value).ToList();
    var creditors = netBalances.Where(x => x.Value > 0).OrderByDescending(x => x.Value).ToList();
    // Greedy matching...
}
```

### 2. CQRS with MediatR
- **Commands**: CreateGroup, CreateExpense, SettleDebt, DeleteExpense
- **Queries**: GetGroups, GetGroupSummary, GetActivity
- Separation of read/write models for scalability

### 3. Event Sourcing (Audit Trail)
- Every financial action (expense added/deleted, settlement made) is stored as an immutable event
- Complete audit trail with timestamp, actor, and description
- Enables activity feed and compliance tracking

### 4. Real-Time Updates (SignalR)
- Clients join group channels via WebSocket
- Live broadcasts on expense/settlement changes
- Automatic balance recalculation pushed to all members

### 5. Split Type Engine
- **Equal**: Fair division with rounding correction
- **Exact**: Manual amount assignment (validates sum = total)
- **Percentage**: % based with precision handling
- **Shares**: Proportional based on share values

---

## 🛠️ Tech Stack

| Component | Technology |
|-----------|-----------|
| Backend | .NET 8 / ASP.NET Core |
| Frontend | Angular 18 (Standalone Components) |
| API Pattern | Minimal APIs with Carter |
| CQRS | MediatR 12.4.1 |
| Validation | FluentValidation 11.9.2 |
| ORM | Entity Framework Core 8 (InMemory) |
| Real-Time | SignalR (WebSocket/SSE/LongPolling) |
| Mapping | Mapster 7.4.0 |
| Documentation | Swagger/OpenAPI |

---

## 🚀 Getting Started

### Prerequisites
- .NET 8 SDK
- Node.js 18+
- npm 9+

### Backend
```bash
cd src/SmartSplit.API
dotnet run --launch-profile http
# API: http://localhost:5003
# Swagger: http://localhost:5003/swagger
# SignalR Hub: ws://localhost:5003/hubs/expenses
```

### Frontend
```bash
cd client
npm install
ng serve
# App: http://localhost:4200
```

### Docker
```bash
docker-compose up --build
# API: http://localhost:5003
# Frontend: http://localhost:4200
```

---

## 📡 API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/groups` | List all groups |
| GET | `/api/groups/{id}` | Get group with members |
| POST | `/api/groups` | Create new group |
| DELETE | `/api/groups/{id}` | Delete group |
| GET | `/api/expenses/group/{groupId}` | Get group expenses |
| POST | `/api/expenses` | Add expense (auto-splits) |
| DELETE | `/api/expenses/{id}` | Delete expense |
| GET | `/api/settlements/summary/{groupId}` | **Balances + Optimized Settlements** |
| POST | `/api/settlements/settle` | Record a payment |
| GET | `/api/settlements/activity/{groupId}` | Event-sourced audit log |

---

## 📂 Project Structure

```
SmartSplit/
├── src/
│   ├── SmartSplit.Domain/           # Entities, Enums, Interfaces
│   ├── SmartSplit.Application/      # CQRS, DebtSimplifier, DTOs
│   ├── SmartSplit.Infrastructure/   # EF Core, Repositories
│   └── SmartSplit.API/              # Endpoints, SignalR Hub, Program.cs
├── client/                          # Angular 18 SPA
│   ├── src/app/
│   │   ├── components/              # GroupList, GroupDetail
│   │   ├── services/                # API Service, SignalR Service
│   │   └── models/                  # TypeScript interfaces
│   └── src/environments/            # API URL config
├── docker-compose.yml
├── Dockerfile
└── README.md
```

---

## 🎓 Interview Talking Points

1. **Algorithm Design**: Debt simplification reduces N² transfers to N-1 using greedy optimization
2. **Clean Architecture**: Strict dependency inversion — Domain has zero dependencies
3. **CQRS**: Command/Query separation via MediatR for maintainability and testability
4. **Event Sourcing**: Immutable audit trail for financial compliance
5. **Real-Time**: SignalR hub with group-based broadcasting
6. **Full Stack**: .NET 8 backend + Angular 18 frontend — end-to-end ownership
7. **Split Types**: Engine handles 4 split strategies with validation
8. **Design Patterns**: Repository, Mediator, Adapter, Factory patterns applied

---

## 📊 Seed Data (for demo)

The app includes a pre-seeded "Goa Trip 2024" group:
- **Members**: Rahul, Priya, Amit, Neha
- **Expenses**: Hotel (₹8,000), Dinner (₹3,200), Scuba (₹6,000)
- **Algorithm output**: 3 optimized settlements instead of potential 6

---

## 📝 License

MIT
