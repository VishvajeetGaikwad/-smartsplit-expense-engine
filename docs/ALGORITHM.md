# Debt Simplification Algorithm — SmartSplit

## The Problem

When a group of N people share expenses, each person may owe different amounts to different others. Settling all debts naively could require up to **N × (N-1) / 2** individual transfers.

| Group Size | Max Naive Transfers | With SmartSplit (max N-1) | Improvement |
|-----------|--------------------|--------------------------:|-------------|
| 3 people | 3 | 2 | 33% fewer |
| 4 people | 6 | 3 | 50% fewer |
| 5 people | 10 | 4 | 60% fewer |
| 6 people | 15 | 5 | 67% fewer |
| 10 people | 45 | 9 | 80% fewer |

---

## Algorithm Overview

**Type**: Greedy Algorithm  
**Time Complexity**: O(N log N) — dominated by sorting  
**Space Complexity**: O(N)  
**Optimality**: Produces minimum number of transfers for most practical cases

### Steps

```
INPUT: List of (MemberId, NetBalance) pairs
       where NetBalance = TotalPaid - TotalOwed

STEP 1: Separate into two groups:
         Debtors   = members with NetBalance < 0 (owe money)
         Creditors = members with NetBalance > 0 (owed money)

STEP 2: Sort Debtors by amount ASCENDING  (most negative first → biggest debtor first)
         Sort Creditors by amount DESCENDING (most positive first → biggest creditor first)

STEP 3: Two-pointer greedy matching:
         i = 0 (first debtor)
         j = 0 (first creditor)
         
         WHILE i < debtors.length AND j < creditors.length:
           transferAmount = MIN(|debtor[i]|, creditor[j])
           Record: debtor[i] pays transferAmount to creditor[j]
           
           Update debtor[i].balance += transferAmount
           Update creditor[j].balance -= transferAmount
           
           IF debtor[i] is settled (balance ≈ 0): advance i
           IF creditor[j] is settled (balance ≈ 0): advance j

OUTPUT: List of (From, To, Amount) transfers
```

---

## Walkthrough — Goa Trip Example

### Input Data

```
Members and what they paid:
  Rahul: paid ₹8,000 (Hotel)
  Priya: paid ₹3,200 (Dinner)
  Amit:  paid ₹6,000 (Scuba)
  Neha:  paid ₹0

Total expenses: ₹17,200
Per person share (equal split): ₹17,200 / 4 = ₹4,300
```

### Step 1: Calculate Net Balances

```
Net Balance = TotalPaid - TotalOwed

Rahul:  ₹8,000 - ₹4,300 = +₹3,700  (creditor — gets money back)
Priya:  ₹3,200 - ₹4,300 = -₹1,100  (debtor — owes money)
Amit:   ₹6,000 - ₹4,300 = +₹1,700  (creditor — gets money back)
Neha:   ₹0     - ₹4,300 = -₹4,300  (debtor — owes money)

✓ Verification: (+3700) + (-1100) + (+1700) + (-4300) = 0  ✓
```

### Step 2: Separate & Sort

```
Debtors (sorted ascending — biggest debt first):
  [0] Neha:  -₹4,300
  [1] Priya: -₹1,100

Creditors (sorted descending — biggest credit first):
  [0] Rahul: +₹3,700
  [1] Amit:  +₹1,700
```

### Step 3: Greedy Matching

```
Iteration 1:
  i=0 (Neha: -4300), j=0 (Rahul: +3700)
  Transfer = MIN(4300, 3700) = ₹3,700
  → Neha pays ₹3,700 to Rahul
  
  Neha:  -4300 + 3700 = -600  (still owes)
  Rahul: +3700 - 3700 = 0     (settled!) → advance j
  
Iteration 2:
  i=0 (Neha: -600), j=1 (Amit: +1700)
  Transfer = MIN(600, 1700) = ₹600
  → Neha pays ₹600 to Amit
  
  Neha: -600 + 600 = 0   (settled!) → advance i
  Amit: +1700 - 600 = +1100  (still owed)

Iteration 3:
  i=1 (Priya: -1100), j=1 (Amit: +1100)
  Transfer = MIN(1100, 1100) = ₹1,100
  → Priya pays ₹1,100 to Amit
  
  Priya: -1100 + 1100 = 0  (settled!) → advance i
  Amit:  +1100 - 1100 = 0  (settled!) → advance j

DONE! All pointers exhausted.
```

### Result

```
╔══════════════════════════════════════════════╗
║  OPTIMIZED SETTLEMENTS (3 transfers):       ║
║                                              ║
║  1. Neha  ──₹3,700──→ Rahul                ║
║  2. Neha  ──₹600────→ Amit                 ║
║  3. Priya ──₹1,100──→ Amit                 ║
║                                              ║
║  vs. Naive approach: up to 6 transfers       ║
║  Improvement: 50% fewer transactions!        ║
╚══════════════════════════════════════════════╝
```

---

## Implementation (C#)

```csharp
public static class DebtSimplifier
{
    public static List<SettlementSuggestionDto> Simplify(List<MemberBalanceDto> balances)
    {
        var suggestions = new List<SettlementSuggestionDto>();

        // Separate into debtors and creditors
        var debtors = balances
            .Where(b => b.NetBalance < -0.01m)
            .Select(b => new BalanceEntry(b.MemberId, b.MemberName, b.NetBalance))
            .OrderBy(b => b.Amount)              // Most negative first
            .ToList();

        var creditors = balances
            .Where(b => b.NetBalance > 0.01m)
            .Select(b => new BalanceEntry(b.MemberId, b.MemberName, b.NetBalance))
            .OrderByDescending(b => b.Amount)    // Most positive first
            .ToList();

        // Greedy two-pointer matching
        int i = 0, j = 0;
        while (i < debtors.Count && j < creditors.Count)
        {
            var debtor = debtors[i];
            var creditor = creditors[j];

            var transferAmount = Math.Min(Math.Abs(debtor.Amount), creditor.Amount);
            transferAmount = Math.Round(transferAmount, 2);

            if (transferAmount > 0.01m)
            {
                suggestions.Add(new SettlementSuggestionDto(
                    debtor.MemberId, debtor.MemberName,
                    creditor.MemberId, creditor.MemberName,
                    transferAmount));
            }

            // Update remaining balances (using record 'with' expression)
            debtors[i] = debtor with { Amount = debtor.Amount + transferAmount };
            creditors[j] = creditor with { Amount = creditor.Amount - transferAmount };

            // Advance pointer for fully settled party
            if (Math.Abs(debtors[i].Amount) < 0.01m) i++;
            if (Math.Abs(creditors[j].Amount) < 0.01m) j++;
        }

        return suggestions;
    }

    private record BalanceEntry(Guid MemberId, string MemberName, decimal Amount);
}
```

---

## Correctness Proof

### Invariant
At every iteration:
- `Sum(debtors[i..].Amount) + Sum(creditors[j..].Amount) = 0`
- All settled members have balance ≈ 0

### Termination
- Each iteration either advances `i`, `j`, or both
- Since both arrays are finite, the loop terminates in at most `N-1` iterations

### Why N-1 is the upper bound
- With N members, at most N-1 have non-zero balances (since balances sum to 0)
- Each transfer settles at least one person completely
- Therefore, at most N-1 transfers are needed

---

## Complexity Analysis

| Step | Operation | Complexity |
|------|-----------|-----------|
| Calculate balances | Iterate expenses | O(M) where M = number of expenses |
| Separate & filter | Linear scan | O(N) |
| Sort debtors | TimSort | O(N log N) |
| Sort creditors | TimSort | O(N log N) |
| Greedy matching | Two pointers | O(N) |
| **Total** | | **O(M + N log N)** |

For typical groups (N < 20 members, M < 100 expenses), this executes in microseconds.

---

## Comparison with Alternatives

| Approach | Complexity | Optimality | Practicality |
|----------|-----------|-----------|--------------|
| **Brute Force** (try all combinations) | O(2^N) | Globally optimal | Infeasible for N > 15 |
| **Graph-based** (min-cost flow) | O(N³) | Globally optimal | Complex implementation |
| **Greedy** (our approach) | O(N log N) | Near-optimal* | Simple, fast, practical |

*The greedy approach produces the minimum number of transfers in almost all practical cases. The only scenario where it's suboptimal is when a specific combination of 3+ simultaneous transfers could reduce count by 1 — extremely rare in real-world expense groups.

---

## Edge Cases Handled

| Case | Handling |
|------|---------|
| All members settled (no debts) | Returns empty list |
| Single debtor, single creditor | One transfer |
| Rounding errors (floating point) | 0.01m epsilon tolerance |
| Member paid exactly their share | Excluded from both lists (balance = 0) |
| Large group (20+ members) | Still O(N log N) — handles gracefully |

---

## Real-World Applications

This exact algorithm (or close variants) is used by:
- **Splitwise** — World's most popular expense splitting app
- **Google Pay Split** — Group expense feature
- **PayTM Group Payments** — Indian payments platform
- **Settle Up** — European expense sharing app

The algorithm is a standard interview question at fintech companies and demonstrates understanding of:
- Greedy algorithms
- Two-pointer technique
- Financial computation (rounding, precision)
- Graph theory (debt as a directed graph)
