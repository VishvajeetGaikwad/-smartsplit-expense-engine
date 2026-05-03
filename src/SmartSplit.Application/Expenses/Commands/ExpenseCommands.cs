using System.Text.Json;
using MediatR;
using SmartSplit.Application.Abstractions;
using SmartSplit.Application.DTOs;
using SmartSplit.Domain.Abstractions;
using SmartSplit.Domain.Entities;
using SmartSplit.Domain.Enums;

namespace SmartSplit.Application.Expenses.Commands;

// ═══════════════════════════════════════════
// Create Expense (with split calculation)
// ═══════════════════════════════════════════
public record CreateExpenseCommand(CreateExpenseRequest Request) : IRequest<ExpenseDto>;

public class CreateExpenseHandler(
    IExpenseRepository expenseRepo,
    IGroupRepository groupRepo,
    IExpenseEventRepository eventRepo,
    INotificationService notifications) : IRequestHandler<CreateExpenseCommand, ExpenseDto>
{
    public async Task<ExpenseDto> Handle(CreateExpenseCommand cmd, CancellationToken ct)
    {
        var req = cmd.Request;
        var group = await groupRepo.GetByIdWithMembersAsync(req.GroupId, ct)
            ?? throw new KeyNotFoundException($"Group {req.GroupId} not found");

        var paidBy = group.Members.FirstOrDefault(m => m.Id == req.PaidByMemberId)
            ?? throw new KeyNotFoundException($"Member {req.PaidByMemberId} not found in group");

        var expense = new Expense
        {
            GroupId = req.GroupId,
            Description = req.Description,
            Amount = req.Amount,
            Currency = req.Currency,
            SplitType = req.SplitType,
            PaidByMemberId = req.PaidByMemberId,
            ExpenseDate = DateTime.UtcNow
        };

        // Calculate splits based on split type
        expense.Splits = CalculateSplits(expense, group.Members, req.SplitDetails);

        var created = await expenseRepo.CreateAsync(expense, ct);

        // Event sourcing: Log the expense creation
        await eventRepo.AddAsync(new ExpenseEvent
        {
            GroupId = req.GroupId,
            EventType = "ExpenseAdded",
            PerformedBy = paidBy.Name,
            Description = $"{paidBy.Name} paid ₹{req.Amount} for \"{req.Description}\"",
            EventData = JsonSerializer.Serialize(req),
            OccurredAt = DateTime.UtcNow
        }, ct);

        var result = new ExpenseDto(
            created.Id,
            created.GroupId,
            created.Description,
            created.Amount,
            created.Currency,
            created.SplitType,
            created.PaidByMemberId,
            paidBy.Name,
            created.ExpenseDate,
            created.Splits.Select(s =>
            {
                var member = group.Members.First(m => m.Id == s.MemberId);
                return new ExpenseSplitDto(s.MemberId, member.Name, s.OwedAmount);
            }).ToList());

        // Real-time notification: broadcast to all group members
        await notifications.NotifyExpenseAdded(req.GroupId, req.Description, req.Amount, paidBy.Name);

        return result;
    }

    private static List<ExpenseSplit> CalculateSplits(
        Expense expense,
        List<GroupMember> members,
        List<SplitDetailRequest>? splitDetails)
    {
        return expense.SplitType switch
        {
            SplitType.Equal => CalculateEqualSplit(expense, members),
            SplitType.Exact => CalculateExactSplit(expense, splitDetails),
            SplitType.Percentage => CalculatePercentageSplit(expense, splitDetails),
            SplitType.Shares => CalculateSharesSplit(expense, splitDetails),
            _ => throw new ArgumentException($"Unknown split type: {expense.SplitType}")
        };
    }

    private static List<ExpenseSplit> CalculateEqualSplit(Expense expense, List<GroupMember> members)
    {
        var perPerson = Math.Round(expense.Amount / members.Count, 2);
        var remainder = expense.Amount - (perPerson * members.Count);

        return members.Select((m, i) => new ExpenseSplit
        {
            ExpenseId = expense.Id,
            MemberId = m.Id,
            OwedAmount = perPerson + (i == 0 ? remainder : 0) // First person absorbs rounding
        }).ToList();
    }

    private static List<ExpenseSplit> CalculateExactSplit(Expense expense, List<SplitDetailRequest>? details)
    {
        if (details is null || details.Count == 0)
            throw new ArgumentException("Exact split requires split details");

        var total = details.Sum(d => d.ExactAmount ?? 0);
        if (Math.Abs(total - expense.Amount) > 0.01m)
            throw new ArgumentException($"Split amounts ({total}) don't add up to expense amount ({expense.Amount})");

        return details.Select(d => new ExpenseSplit
        {
            ExpenseId = expense.Id,
            MemberId = d.MemberId,
            OwedAmount = d.ExactAmount ?? 0
        }).ToList();
    }

    private static List<ExpenseSplit> CalculatePercentageSplit(Expense expense, List<SplitDetailRequest>? details)
    {
        if (details is null || details.Count == 0)
            throw new ArgumentException("Percentage split requires split details");

        var totalPct = details.Sum(d => d.Percentage ?? 0);
        if (Math.Abs(totalPct - 100) > 0.01m)
            throw new ArgumentException($"Percentages ({totalPct}%) don't add up to 100%");

        return details.Select(d => new ExpenseSplit
        {
            ExpenseId = expense.Id,
            MemberId = d.MemberId,
            OwedAmount = Math.Round(expense.Amount * (d.Percentage ?? 0) / 100, 2),
            Percentage = d.Percentage
        }).ToList();
    }

    private static List<ExpenseSplit> CalculateSharesSplit(Expense expense, List<SplitDetailRequest>? details)
    {
        if (details is null || details.Count == 0)
            throw new ArgumentException("Shares split requires split details");

        var totalShares = details.Sum(d => d.ShareValue ?? 0);
        if (totalShares == 0)
            throw new ArgumentException("Total shares cannot be zero");

        return details.Select(d => new ExpenseSplit
        {
            ExpenseId = expense.Id,
            MemberId = d.MemberId,
            OwedAmount = Math.Round(expense.Amount * (d.ShareValue ?? 0) / totalShares, 2),
            ShareValue = d.ShareValue
        }).ToList();
    }
}

// ═══════════════════════════════════════════
// Delete Expense
// ═══════════════════════════════════════════
public record DeleteExpenseCommand(Guid ExpenseId) : IRequest<bool>;

public class DeleteExpenseHandler(
    IExpenseRepository expenseRepo,
    IExpenseEventRepository eventRepo,
    INotificationService notifications) : IRequestHandler<DeleteExpenseCommand, bool>
{
    public async Task<bool> Handle(DeleteExpenseCommand cmd, CancellationToken ct)
    {
        var expense = await expenseRepo.GetByIdAsync(cmd.ExpenseId, ct)
            ?? throw new KeyNotFoundException($"Expense {cmd.ExpenseId} not found");

        await expenseRepo.DeleteAsync(cmd.ExpenseId, ct);

        await eventRepo.AddAsync(new ExpenseEvent
        {
            GroupId = expense.GroupId,
            EventType = "ExpenseDeleted",
            PerformedBy = "System",
            Description = $"Expense \"{expense.Description}\" (₹{expense.Amount}) was deleted",
            OccurredAt = DateTime.UtcNow
        }, ct);

        // Real-time notification
        await notifications.NotifyExpenseDeleted(expense.GroupId, expense.Id, expense.Description);

        return true;
    }
}
