using SmartSplit.Domain.Common;

namespace SmartSplit.Domain.Entities;

public class Group : Entity
{
    public string Name { get; set; } = default!;
    public string? Description { get; set; }
    public string CreatedBy { get; set; } = default!;

    // Navigation
    public List<GroupMember> Members { get; set; } = new();
    public List<Expense> Expenses { get; set; } = new();
}
