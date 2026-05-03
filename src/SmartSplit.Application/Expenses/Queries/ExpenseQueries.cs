using MediatR;
using SmartSplit.Application.DTOs;
using SmartSplit.Domain.Abstractions;

namespace SmartSplit.Application.Expenses.Queries;

// ═══════════════════════════════════════════
// Get Expenses by Group
// ═══════════════════════════════════════════
public record GetExpensesByGroupQuery(Guid GroupId) : IRequest<IReadOnlyList<ExpenseDto>>;

public class GetExpensesByGroupHandler(
    IExpenseRepository expenseRepo,
    IGroupRepository groupRepo) : IRequestHandler<GetExpensesByGroupQuery, IReadOnlyList<ExpenseDto>>
{
    public async Task<IReadOnlyList<ExpenseDto>> Handle(GetExpensesByGroupQuery query, CancellationToken ct)
    {
        var group = await groupRepo.GetByIdWithMembersAsync(query.GroupId, ct);
        var memberLookup = group?.Members.ToDictionary(m => m.Id, m => m.Name) ?? new();

        var expenses = await expenseRepo.GetByGroupIdAsync(query.GroupId, ct);

        return expenses.Select(e => new ExpenseDto(
            e.Id,
            e.GroupId,
            e.Description,
            e.Amount,
            e.Currency,
            e.SplitType,
            e.PaidByMemberId,
            memberLookup.GetValueOrDefault(e.PaidByMemberId, "Unknown"),
            e.ExpenseDate,
            e.Splits.Select(s => new ExpenseSplitDto(
                s.MemberId,
                memberLookup.GetValueOrDefault(s.MemberId, "Unknown"),
                s.OwedAmount
            )).ToList()
        )).ToList();
    }
}
