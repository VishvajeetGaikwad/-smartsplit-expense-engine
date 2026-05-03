# API Documentation — SmartSplit

**Base URL**: `http://localhost:5003`  
**Swagger UI**: `http://localhost:5003/swagger`  
**Content-Type**: `application/json`

---

## Groups

### GET /api/groups

List all groups with their members.

**Response** `200 OK`
```json
[
  {
    "id": "11111111-1111-1111-1111-111111111111",
    "name": "Goa Trip 2024",
    "description": "Annual friends trip to Goa",
    "createdBy": "Rahul",
    "createdAt": "2024-12-01T00:00:00Z",
    "members": [
      { "id": "aaaa1111-1111-1111-1111-111111111111", "name": "Rahul", "email": "rahul@email.com" },
      { "id": "aaaa2222-2222-2222-2222-222222222222", "name": "Priya", "email": "priya@email.com" },
      { "id": "aaaa3333-3333-3333-3333-333333333333", "name": "Amit", "email": "amit@email.com" },
      { "id": "aaaa4444-4444-4444-4444-444444444444", "name": "Neha", "email": "neha@email.com" }
    ]
  }
]
```

---

### GET /api/groups/{id}

Get a single group by ID.

**Parameters**
| Name | Type | Location | Required |
|------|------|----------|----------|
| id | Guid | Path | Yes |

**Response** `200 OK` — Same structure as above (single object)  
**Response** `404 Not Found` — `{ "error": "Group {id} not found" }`

---

### POST /api/groups

Create a new group with members.

**Request Body**
```json
{
  "name": "Weekend Trip",
  "description": "Lonavala trip with college friends",
  "createdBy": "Vishva",
  "members": [
    { "name": "Vishva", "email": "vishva@email.com" },
    { "name": "Rohan", "email": "rohan@email.com" },
    { "name": "Sneha", "email": "sneha@email.com" }
  ]
}
```

**Response** `201 Created`
```json
{
  "id": "b8648198-389a-432f-9bf6-6b721b1e1521",
  "name": "Weekend Trip",
  "description": "Lonavala trip with college friends",
  "createdBy": "Vishva",
  "createdAt": "2026-05-03T05:17:36.729Z",
  "members": [
    { "id": "fa0dd0d7-5038-4c52-adbf-5e92477d773f", "name": "Vishva", "email": "vishva@email.com" },
    { "id": "18596be3-37b8-4c90-be8e-60b2cc03ea4b", "name": "Rohan", "email": "rohan@email.com" },
    { "id": "2b750a84-6834-48b4-a07b-ede1de7f8945", "name": "Sneha", "email": "sneha@email.com" }
  ]
}
```

---

### DELETE /api/groups/{id}

Delete a group and all associated data.

**Response** `204 No Content`

---

## Expenses

### GET /api/expenses/group/{groupId}

List all expenses for a specific group.

**Response** `200 OK`
```json
[
  {
    "id": "eeee1111-1111-1111-1111-111111111111",
    "groupId": "11111111-1111-1111-1111-111111111111",
    "description": "Hotel booking",
    "amount": 8000,
    "currency": 0,
    "splitType": 0,
    "paidByMemberId": "aaaa1111-1111-1111-1111-111111111111",
    "paidByName": "Rahul",
    "expenseDate": "2024-12-15T00:00:00Z",
    "splits": [
      { "memberId": "aaaa1111-...", "memberName": "Rahul", "owedAmount": 2000 },
      { "memberId": "aaaa2222-...", "memberName": "Priya", "owedAmount": 2000 },
      { "memberId": "aaaa3333-...", "memberName": "Amit", "owedAmount": 2000 },
      { "memberId": "aaaa4444-...", "memberName": "Neha", "owedAmount": 2000 }
    ]
  }
]
```

---

### POST /api/expenses

Add a new expense. Splits are auto-calculated based on `splitType`.

#### Equal Split (splitType: 0)
```json
{
  "groupId": "11111111-1111-1111-1111-111111111111",
  "description": "Taxi to airport",
  "amount": 1200,
  "currency": 0,
  "splitType": 0,
  "paidByMemberId": "aaaa1111-1111-1111-1111-111111111111"
}
```
→ Auto-splits ₹1,200 / 4 = ₹300 per member

#### Exact Split (splitType: 1)
```json
{
  "groupId": "11111111-1111-1111-1111-111111111111",
  "description": "Dinner",
  "amount": 5000,
  "currency": 0,
  "splitType": 1,
  "paidByMemberId": "aaaa2222-2222-2222-2222-222222222222",
  "splitDetails": [
    { "memberId": "aaaa1111-...", "exactAmount": 1500 },
    { "memberId": "aaaa2222-...", "exactAmount": 1200 },
    { "memberId": "aaaa3333-...", "exactAmount": 1300 },
    { "memberId": "aaaa4444-...", "exactAmount": 1000 }
  ]
}
```
→ Validates: sum of exactAmounts must equal total (5000)

#### Percentage Split (splitType: 2)
```json
{
  "groupId": "11111111-1111-1111-1111-111111111111",
  "description": "Rent",
  "amount": 30000,
  "currency": 0,
  "splitType": 2,
  "paidByMemberId": "aaaa1111-1111-1111-1111-111111111111",
  "splitDetails": [
    { "memberId": "aaaa1111-...", "percentage": 40 },
    { "memberId": "aaaa2222-...", "percentage": 30 },
    { "memberId": "aaaa3333-...", "percentage": 30 }
  ]
}
```
→ Validates: percentages must sum to 100

#### Shares Split (splitType: 3)
```json
{
  "groupId": "11111111-1111-1111-1111-111111111111",
  "description": "Pizza (8 slices)",
  "amount": 800,
  "currency": 0,
  "splitType": 3,
  "paidByMemberId": "aaaa3333-3333-3333-3333-333333333333",
  "splitDetails": [
    { "memberId": "aaaa1111-...", "shareValue": 3 },
    { "memberId": "aaaa2222-...", "shareValue": 2 },
    { "memberId": "aaaa3333-...", "shareValue": 2 },
    { "memberId": "aaaa4444-...", "shareValue": 1 }
  ]
}
```
→ Total shares = 8. Rahul owes ₹300 (3/8), Priya ₹200 (2/8), etc.

**Response** `201 Created` — Full expense with calculated splits

**Error Responses**
- `400` — Split amounts don't add up / Percentages don't sum to 100
- `404` — Group or member not found

---

### DELETE /api/expenses/{id}

Delete an expense. Logged in event trail.

**Response** `204 No Content`  
**Response** `404` — Expense not found

---

## Settlements

### GET /api/settlements/summary/{groupId}

**The main dashboard endpoint.** Returns:
1. Total expenses and per-person breakdown
2. Net balance for each member (positive = gets back, negative = owes)
3. **Optimized settlement suggestions** from the Debt Simplification Algorithm

**Response** `200 OK`
```json
{
  "groupId": "11111111-1111-1111-1111-111111111111",
  "groupName": "Goa Trip 2024",
  "totalExpenses": 17200,
  "expenseCount": 3,
  "memberCount": 4,
  "balances": [
    {
      "memberId": "aaaa1111-...",
      "memberName": "Rahul",
      "totalPaid": 8000,
      "totalOwed": 4300,
      "netBalance": 3700
    },
    {
      "memberId": "aaaa2222-...",
      "memberName": "Priya",
      "totalPaid": 3200,
      "totalOwed": 4300,
      "netBalance": -1100
    },
    {
      "memberId": "aaaa3333-...",
      "memberName": "Amit",
      "totalPaid": 6000,
      "totalOwed": 4300,
      "netBalance": 1700
    },
    {
      "memberId": "aaaa4444-...",
      "memberName": "Neha",
      "totalPaid": 0,
      "totalOwed": 4300,
      "netBalance": -4300
    }
  ],
  "suggestedSettlements": [
    {
      "fromMemberId": "aaaa4444-...",
      "fromMemberName": "Neha",
      "toMemberId": "aaaa1111-...",
      "toMemberName": "Rahul",
      "amount": 3700
    },
    {
      "fromMemberId": "aaaa4444-...",
      "fromMemberName": "Neha",
      "toMemberId": "aaaa3333-...",
      "toMemberName": "Amit",
      "amount": 600
    },
    {
      "fromMemberId": "aaaa2222-...",
      "fromMemberName": "Priya",
      "toMemberId": "aaaa3333-...",
      "toMemberName": "Amit",
      "amount": 1100
    }
  ]
}
```

---

### POST /api/settlements/settle

Record an actual payment between two members.

**Request Body**
```json
{
  "groupId": "11111111-1111-1111-1111-111111111111",
  "fromMemberId": "aaaa4444-4444-4444-4444-444444444444",
  "toMemberId": "aaaa1111-1111-1111-1111-111111111111",
  "amount": 3700,
  "note": "UPI transfer"
}
```

**Response** `201 Created`
```json
{
  "id": "new-settlement-guid",
  "groupId": "11111111-...",
  "fromMemberId": "aaaa4444-...",
  "fromMemberName": "Neha",
  "toMemberId": "aaaa1111-...",
  "toMemberName": "Rahul",
  "amount": 3700,
  "isSettled": true,
  "settledAt": "2026-05-03T05:20:00Z"
}
```

---

### GET /api/settlements/activity/{groupId}

Full event-sourced activity log for the group.

**Response** `200 OK`
```json
[
  {
    "id": "event-guid",
    "eventType": "ExpenseAdded",
    "performedBy": "Rahul",
    "description": "Rahul paid ₹8000 for \"Hotel booking\"",
    "occurredAt": "2024-12-15T00:00:00Z"
  },
  {
    "id": "event-guid-2",
    "eventType": "SettlementMade",
    "performedBy": "Neha",
    "description": "Neha paid ₹3700 to Rahul",
    "occurredAt": "2026-05-03T05:20:00Z"
  }
]
```

---

## Health Check

### GET /health

**Response** `200 OK` — `"Healthy"`

---

## SignalR Hub

**Endpoint**: `ws://localhost:5003/hubs/expenses`

### Client → Server Methods

| Method | Parameters | Description |
|--------|-----------|-------------|
| `JoinGroup` | `groupId: string` | Subscribe to a group's real-time updates |
| `LeaveGroup` | `groupId: string` | Unsubscribe from a group |

### Server → Client Events

| Event | Payload | When |
|-------|---------|------|
| `Connected` | `connectionId` | On initial connection |
| `JoinedGroup` | `groupId` | After subscribing |
| `ExpenseAdded` | `{ groupId, description, amount, paidBy, timestamp }` | New expense created |
| `ExpenseDeleted` | `{ groupId, expenseId, description, timestamp }` | Expense removed |
| `SettlementMade` | `{ groupId, fromMember, toMember, amount, timestamp }` | Payment recorded |
| `BalancesUpdated` | `{ groupId, summary, timestamp }` | After any financial change |

---

## Enum Values

### Currency
| Value | Name | Symbol |
|-------|------|--------|
| 0 | INR | ₹ |
| 1 | USD | $ |
| 2 | EUR | € |
| 3 | GBP | £ |

### SplitType
| Value | Name | Description |
|-------|------|-------------|
| 0 | Equal | Split evenly among all group members |
| 1 | Exact | Specify exact amount per member |
| 2 | Percentage | Specify percentage per member (must sum to 100) |
| 3 | Shares | Specify share units per member (proportional) |

---

## Error Handling

All errors return JSON in this format:

```json
{
  "error": "Human-readable error message"
}
```

| Status Code | Meaning | Example |
|-------------|---------|---------|
| 400 | Bad Request | "Split amounts don't add up to expense amount" |
| 404 | Not Found | "Group {id} not found" |
| 500 | Internal Error | "An unexpected error occurred" |
