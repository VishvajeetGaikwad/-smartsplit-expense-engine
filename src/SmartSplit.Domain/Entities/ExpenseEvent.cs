using SmartSplit.Domain.Common;

namespace SmartSplit.Domain.Entities;

/// <summary>
/// Event sourcing: Immutable log of every action that happened in a group.
/// Enables full audit trail and "undo" capability.
/// </summary>
public class ExpenseEvent : Entity
{
    public Guid GroupId { get; set; }
    public string EventType { get; set; } = default!;  // "ExpenseAdded", "ExpenseDeleted", "SettlementMade"
    public string PerformedBy { get; set; } = default!;
    public string Description { get; set; } = default!;
    public string? EventData { get; set; }  // JSON snapshot of the entity
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
