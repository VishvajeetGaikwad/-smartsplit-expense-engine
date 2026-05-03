using MediatR;
using SmartSplit.Application.DTOs;
using SmartSplit.Application.Services;
using SmartSplit.Domain.Abstractions;

namespace SmartSplit.Application.Settlements.Queries;

// ═══════════════════════════════════════════
// Get Group Summary (Balances + Suggested Settlements)
// This is the main dashboard query
// ═══════════════════════════════════════════
public record GetGroupSummaryQuery(Guid GroupId) : IRequest<GroupSummaryDto>;

public class GetGroupSummaryHandler(
    IGroupRepository groupRepo,
    IExpenseRepository expenseRepo,
    ISettlementRepository settlementRepo) : IRequestHandler<GetGroupSummaryQuery, GroupSummaryDto>
{
    public async Task<GroupSummaryDto> Handle(GetGroupSummaryQuery query, CancellationToken ct)
    {
        var group = await groupRepo.GetByIdWithMembersAsync(query.GroupId, ct)
            ?? throw new KeyNotFoundException($"Group {query.GroupId} not found");

        var expenses = await expenseRepo.GetByGroupIdAsync(query.GroupId, ct);
        var settlements = await settlementRepo.GetByGroupIdAsync(query.GroupId, ct);

        // Calculate balances for each member
        var balances = CalculateBalances(group.Members, expenses, settlements);

        // Run debt simplification algorithm
        var suggestedSettlements = DebtSimplifier.Simplify(balances);

        return new GroupSummaryDto(
            group.Id,
            group.Name,
            expenses.Sum(e => e.Amount),
            expenses.Count,
            group.Members.Count,
            balances,
            suggestedSettlements);
    }

    private static List<MemberBalanceDto> CalculateBalances(
        List<Domain.Entities.GroupMember> members,
        IReadOnlyList<Domain.Entities.Expense> expenses,
        IReadOnlyList<Domain.Entities.Settlement> settlements)
    {
        var balances = new Dictionary<Guid, (decimal TotalPaid, decimal TotalOwed)>();

        // Initialize all members
        foreach (var member in members)
            balances[member.Id] = (0, 0);

        // Process expenses
        foreach (var expense in expenses)
        {
            // Person who paid gets credit
            if (balances.ContainsKey(expense.PaidByMemberId))
            {
                var current = balances[expense.PaidByMemberId];
                balances[expense.PaidByMemberId] = (current.TotalPaid + expense.Amount, current.TotalOwed);
            }

            // Each split member owes their share
            foreach (var split in expense.Splits)
            {
                if (balances.ContainsKey(split.MemberId))
                {
                    var current = balances[split.MemberId];
                    balances[split.MemberId] = (current.TotalPaid, current.TotalOwed + split.OwedAmount);
                }
            }
        }

        // Process existing settlements (reduce debts)
        foreach (var settlement in settlements.Where(s => s.IsSettled))
        {
            // From member paid, so reduce their debt
            if (balances.ContainsKey(settlement.FromMemberId))
            {
                var current = balances[settlement.FromMemberId];
                balances[settlement.FromMemberId] = (current.TotalPaid + settlement.Amount, current.TotalOwed);
            }

            // To member received, so reduce their credit
            if (balances.ContainsKey(settlement.ToMemberId))
            {
                var current = balances[settlement.ToMemberId];
                balances[settlement.ToMemberId] = (current.TotalPaid, current.TotalOwed + settlement.Amount);
            }
        }

        return members.Select(m =>
        {
            var (totalPaid, totalOwed) = balances.GetValueOrDefault(m.Id);
            return new MemberBalanceDto(
                m.Id,
                m.Name,
                Math.Round(totalPaid, 2),
                Math.Round(totalOwed, 2),
                Math.Round(totalPaid - totalOwed, 2)  // Positive = owed money, Negative = owes money
            );
        }).ToList();
    }
}

// ═══════════════════════════════════════════
// Get Activity Log (Event Sourcing)
// ═══════════════════════════════════════════
public record GetGroupActivityQuery(Guid GroupId) : IRequest<IReadOnlyList<ExpenseEventDto>>;

public class GetGroupActivityHandler(
    IExpenseEventRepository eventRepo) : IRequestHandler<GetGroupActivityQuery, IReadOnlyList<ExpenseEventDto>>
{
    public async Task<IReadOnlyList<ExpenseEventDto>> Handle(GetGroupActivityQuery query, CancellationToken ct)
    {
        var events = await eventRepo.GetByGroupIdAsync(query.GroupId, ct);
        return events.Select(e => new ExpenseEventDto(
            e.Id,
            e.EventType,
            e.PerformedBy,
            e.Description,
            e.OccurredAt
        )).ToList();
    }
}
