using Microsoft.AspNetCore.SignalR;
using SmartSplit.API.Hubs;
using SmartSplit.Application.Abstractions;

namespace SmartSplit.API.Services;

/// <summary>
/// SignalR implementation of INotificationService.
/// Broadcasts real-time updates to all clients subscribed to a group.
/// 
/// Design Pattern: Adapter Pattern
/// - Adapts the Application layer's INotificationService interface
///   to the concrete SignalR IHubContext infrastructure.
/// </summary>
public class SignalRNotificationService(IHubContext<ExpenseHub> hubContext) : INotificationService
{
    public async Task NotifyExpenseAdded(Guid groupId, string description, decimal amount, string paidBy)
    {
        await hubContext.Clients.Group(groupId.ToString()).SendAsync("ExpenseAdded", new
        {
            GroupId = groupId,
            Description = description,
            Amount = amount,
            PaidBy = paidBy,
            Timestamp = DateTime.UtcNow
        });
    }

    public async Task NotifyExpenseDeleted(Guid groupId, Guid expenseId, string description)
    {
        await hubContext.Clients.Group(groupId.ToString()).SendAsync("ExpenseDeleted", new
        {
            GroupId = groupId,
            ExpenseId = expenseId,
            Description = description,
            Timestamp = DateTime.UtcNow
        });
    }

    public async Task NotifySettlementMade(Guid groupId, string fromMember, string toMember, decimal amount)
    {
        await hubContext.Clients.Group(groupId.ToString()).SendAsync("SettlementMade", new
        {
            GroupId = groupId,
            FromMember = fromMember,
            ToMember = toMember,
            Amount = amount,
            Timestamp = DateTime.UtcNow
        });
    }

    public async Task NotifyBalancesUpdated(Guid groupId, object balanceSummary)
    {
        await hubContext.Clients.Group(groupId.ToString()).SendAsync("BalancesUpdated", new
        {
            GroupId = groupId,
            Summary = balanceSummary,
            Timestamp = DateTime.UtcNow
        });
    }
}
