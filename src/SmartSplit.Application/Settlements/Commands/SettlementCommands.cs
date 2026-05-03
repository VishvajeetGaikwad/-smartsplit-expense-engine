using MediatR;
using SmartSplit.Application.Abstractions;
using SmartSplit.Application.DTOs;
using SmartSplit.Domain.Abstractions;
using SmartSplit.Domain.Entities;

namespace SmartSplit.Application.Settlements.Commands;

// ═══════════════════════════════════════════
// Settle Debt (Mark a payment between members)
// ═══════════════════════════════════════════
public record SettleDebtCommand(SettleDebtRequest Request) : IRequest<SettlementDto>;

public class SettleDebtHandler(
    ISettlementRepository settlementRepo,
    IGroupRepository groupRepo,
    IExpenseEventRepository eventRepo,
    INotificationService notifications) : IRequestHandler<SettleDebtCommand, SettlementDto>
{
    public async Task<SettlementDto> Handle(SettleDebtCommand cmd, CancellationToken ct)
    {
        var req = cmd.Request;
        var group = await groupRepo.GetByIdWithMembersAsync(req.GroupId, ct)
            ?? throw new KeyNotFoundException($"Group {req.GroupId} not found");

        var from = group.Members.FirstOrDefault(m => m.Id == req.FromMemberId)
            ?? throw new KeyNotFoundException($"Member {req.FromMemberId} not found");
        var to = group.Members.FirstOrDefault(m => m.Id == req.ToMemberId)
            ?? throw new KeyNotFoundException($"Member {req.ToMemberId} not found");

        var settlement = new Settlement
        {
            GroupId = req.GroupId,
            FromMemberId = req.FromMemberId,
            ToMemberId = req.ToMemberId,
            Amount = req.Amount,
            IsSettled = true,
            SettledAt = DateTime.UtcNow,
            Note = req.Note
        };

        var created = await settlementRepo.CreateAsync(settlement, ct);

        // Event sourcing
        await eventRepo.AddAsync(new ExpenseEvent
        {
            GroupId = req.GroupId,
            EventType = "SettlementMade",
            PerformedBy = from.Name,
            Description = $"{from.Name} paid ₹{req.Amount} to {to.Name}",
            OccurredAt = DateTime.UtcNow
        }, ct);

        var result = new SettlementDto(
            created.Id,
            created.GroupId,
            created.FromMemberId,
            from.Name,
            created.ToMemberId,
            to.Name,
            created.Amount,
            created.IsSettled,
            created.SettledAt);

        // Real-time notification
        await notifications.NotifySettlementMade(req.GroupId, from.Name, to.Name, req.Amount);

        return result;
    }
}
