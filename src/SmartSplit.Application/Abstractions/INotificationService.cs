namespace SmartSplit.Application.Abstractions;

/// <summary>
/// Abstraction for real-time notifications to connected clients.
/// Follows Clean Architecture — Application layer defines the contract,
/// Infrastructure/API layer provides the SignalR implementation.
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// Notifies all clients in a group that an expense was added.
    /// </summary>
    Task NotifyExpenseAdded(Guid groupId, string description, decimal amount, string paidBy);

    /// <summary>
    /// Notifies all clients in a group that an expense was deleted.
    /// </summary>
    Task NotifyExpenseDeleted(Guid groupId, Guid expenseId, string description);

    /// <summary>
    /// Notifies all clients in a group that a settlement was made.
    /// </summary>
    Task NotifySettlementMade(Guid groupId, string fromMember, string toMember, decimal amount);

    /// <summary>
    /// Sends updated balance summary to all clients in a group.
    /// Called after any financial change.
    /// </summary>
    Task NotifyBalancesUpdated(Guid groupId, object balanceSummary);
}
