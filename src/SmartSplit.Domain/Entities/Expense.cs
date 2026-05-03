using SmartSplit.Domain.Common;
using SmartSplit.Domain.Enums;

namespace SmartSplit.Domain.Entities;

public class Expense : Entity
{
    public Guid GroupId { get; set; }
    public string Description { get; set; } = default!;
    public decimal Amount { get; set; }
    public Currency Currency { get; set; } = Currency.INR;
    public SplitType SplitType { get; set; } = SplitType.Equal;
    public Guid PaidByMemberId { get; set; }
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;

    // Navigation
    public Group Group { get; set; } = default!;
    public GroupMember PaidBy { get; set; } = default!;
    public List<ExpenseSplit> Splits { get; set; } = new();
}
