using SmartSplit.Application.DTOs;

namespace SmartSplit.Application.Services;

/// <summary>
/// Debt Simplification Algorithm
/// 
/// PROBLEM:
/// In a group of N people with M expenses, naively settling requires up to N*(N-1)/2 transfers.
/// Example: 5 friends, 20 expenses → up to 10 settlement transfers.
/// 
/// SOLUTION:
/// 1. Calculate net balance for each member (total paid - total owed)
/// 2. Separate into creditors (net positive) and debtors (net negative)
/// 3. Greedily match largest debtor with largest creditor
/// 4. This reduces transfers to at most N-1 (optimal for most cases)
/// 
/// COMPLEXITY: O(N log N) due to sorting — much better than brute-force O(2^N)
/// 
/// Real-world usage: This is how Splitwise, Google Pay Split, and PayTM settle group expenses.
/// </summary>
public static class DebtSimplifier
{
    /// <summary>
    /// Takes member balances and produces the minimum number of transfers needed to settle all debts.
    /// </summary>
    public static List<SettlementSuggestionDto> Simplify(List<MemberBalanceDto> balances)
    {
        var suggestions = new List<SettlementSuggestionDto>();

        // Separate into debtors (owe money, negative balance) and creditors (owed money, positive balance)
        var debtors = balances
            .Where(b => b.NetBalance < -0.01m)
            .Select(b => new BalanceEntry(b.MemberId, b.MemberName, b.NetBalance))
            .OrderBy(b => b.Amount)     // Most negative first (largest debtor)
            .ToList();

        var creditors = balances
            .Where(b => b.NetBalance > 0.01m)
            .Select(b => new BalanceEntry(b.MemberId, b.MemberName, b.NetBalance))
            .OrderByDescending(b => b.Amount)  // Most positive first (largest creditor)
            .ToList();

        // Greedy algorithm: Match largest debtor with largest creditor
        int i = 0, j = 0;
        while (i < debtors.Count && j < creditors.Count)
        {
            var debtor = debtors[i];
            var creditor = creditors[j];

            // Transfer amount is the minimum of what debtor owes and what creditor is owed
            var transferAmount = Math.Min(Math.Abs(debtor.Amount), creditor.Amount);
            transferAmount = Math.Round(transferAmount, 2);

            if (transferAmount > 0.01m)
            {
                suggestions.Add(new SettlementSuggestionDto(
                    debtor.MemberId,
                    debtor.MemberName,
                    creditor.MemberId,
                    creditor.MemberName,
                    transferAmount));
            }

            // Update remaining balances
            debtors[i] = debtor with { Amount = debtor.Amount + transferAmount };
            creditors[j] = creditor with { Amount = creditor.Amount - transferAmount };

            // Move to next if settled
            if (Math.Abs(debtors[i].Amount) < 0.01m) i++;
            if (Math.Abs(creditors[j].Amount) < 0.01m) j++;
        }

        return suggestions;
    }

    private record BalanceEntry(Guid MemberId, string MemberName, decimal Amount);
}
