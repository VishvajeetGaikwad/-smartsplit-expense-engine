using Microsoft.AspNetCore.SignalR;

namespace SmartSplit.API.Hubs;

/// <summary>
/// SignalR Hub for real-time expense & settlement notifications.
/// 
/// Clients join a group channel and receive live updates:
/// - ExpenseAdded / ExpenseDeleted
/// - SettlementMade
/// - BalancesUpdated (full recalculated summary)
/// 
/// Interview talking point: Demonstrates real-time communication pattern
/// with group-based broadcasting using SignalR Groups.
/// </summary>
public class ExpenseHub : Hub
{
    /// <summary>
    /// Client calls this to subscribe to a specific group's updates.
    /// Maps to SignalR Groups — each expense group = one SignalR group.
    /// </summary>
    public async Task JoinGroup(string groupId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, groupId);
        await Clients.Caller.SendAsync("JoinedGroup", groupId);
    }

    /// <summary>
    /// Client calls this to unsubscribe from a group's updates.
    /// </summary>
    public async Task LeaveGroup(string groupId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupId);
        await Clients.Caller.SendAsync("LeftGroup", groupId);
    }

    public override async Task OnConnectedAsync()
    {
        await Clients.Caller.SendAsync("Connected", Context.ConnectionId);
        await base.OnConnectedAsync();
    }
}
