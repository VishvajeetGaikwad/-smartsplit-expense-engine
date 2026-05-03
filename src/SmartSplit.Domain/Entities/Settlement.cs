using SmartSplit.Domain.Common;

namespace SmartSplit.Domain.Entities;

/// <summary>
/// Represents a settlement (payment) between two members to clear debt.
/// </summary>
public class Settlement : Entity
{
    public Guid GroupId { get; set; }
    public Guid FromMemberId { get; set; }
    public Guid ToMemberId { get; set; }
    public decimal Amount { get; set; }
    public bool IsSettled { get; set; } = false;
    public DateTime? SettledAt { get; set; }
    public string? Note { get; set; }

    // Navigation
    public Group Group { get; set; } = default!;
    public GroupMember FromMember { get; set; } = default!;
    public GroupMember ToMember { get; set; } = default!;
}
