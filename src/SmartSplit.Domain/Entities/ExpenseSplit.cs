using SmartSplit.Domain.Common;

namespace SmartSplit.Domain.Entities;

/// <summary>
/// Represents how an expense is split among members.
/// Each record = one member's share of an expense.
/// </summary>
public class ExpenseSplit : Entity
{
    public Guid ExpenseId { get; set; }
    public Guid MemberId { get; set; }

    /// <summary>
    /// The amount this member owes for this expense.
    /// For Equal split: Amount / MemberCount.
    /// For Exact: Specified amount.
    /// For Percentage: Amount * (Percentage / 100).
    /// For Shares: Amount * (ShareValue / TotalShares).
    /// </summary>
    public decimal OwedAmount { get; set; }

    /// <summary>
    /// Used for Percentage split type (0-100).
    /// </summary>
    public decimal? Percentage { get; set; }

    /// <summary>
    /// Used for Shares split type (e.g., 2 shares out of 5 total).
    /// </summary>
    public int? ShareValue { get; set; }

    // Navigation
    public Expense Expense { get; set; } = default!;
    public GroupMember Member { get; set; } = default!;
}
