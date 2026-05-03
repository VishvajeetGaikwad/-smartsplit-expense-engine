using Microsoft.EntityFrameworkCore;
using SmartSplit.Domain.Abstractions;
using SmartSplit.Domain.Entities;
using SmartSplit.Infrastructure.Data;

namespace SmartSplit.Infrastructure.Repositories;

public class GroupRepository(SmartSplitDbContext db) : IGroupRepository
{
    public async Task<Group?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await db.Groups.FindAsync([id], ct);

    public async Task<Group?> GetByIdWithMembersAsync(Guid id, CancellationToken ct = default)
        => await db.Groups
            .Include(g => g.Members)
            .FirstOrDefaultAsync(g => g.Id == id, ct);

    public async Task<Group?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default)
        => await db.Groups
            .Include(g => g.Members)
            .Include(g => g.Expenses).ThenInclude(e => e.Splits)
            .FirstOrDefaultAsync(g => g.Id == id, ct);

    public async Task<IReadOnlyList<Group>> GetAllAsync(CancellationToken ct = default)
        => await db.Groups.Include(g => g.Members).OrderByDescending(g => g.CreatedAt).ToListAsync(ct);

    public async Task<Group> CreateAsync(Group group, CancellationToken ct = default)
    {
        db.Groups.Add(group);
        await db.SaveChangesAsync(ct);
        return group;
    }

    public async Task UpdateAsync(Group group, CancellationToken ct = default)
    {
        group.UpdatedAt = DateTime.UtcNow;
        db.Groups.Update(group);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var group = await db.Groups.FindAsync([id], ct);
        if (group is not null)
        {
            db.Groups.Remove(group);
            await db.SaveChangesAsync(ct);
        }
    }
}

public class ExpenseRepository(SmartSplitDbContext db) : IExpenseRepository
{
    public async Task<Expense?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await db.Expenses.Include(e => e.Splits).FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<IReadOnlyList<Expense>> GetByGroupIdAsync(Guid groupId, CancellationToken ct = default)
        => await db.Expenses
            .Include(e => e.Splits)
            .Where(e => e.GroupId == groupId)
            .OrderByDescending(e => e.ExpenseDate)
            .ToListAsync(ct);

    public async Task<Expense> CreateAsync(Expense expense, CancellationToken ct = default)
    {
        db.Expenses.Add(expense);
        await db.SaveChangesAsync(ct);
        return expense;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var expense = await db.Expenses.FindAsync([id], ct);
        if (expense is not null)
        {
            db.Expenses.Remove(expense);
            await db.SaveChangesAsync(ct);
        }
    }
}

public class SettlementRepository(SmartSplitDbContext db) : ISettlementRepository
{
    public async Task<IReadOnlyList<Settlement>> GetByGroupIdAsync(Guid groupId, CancellationToken ct = default)
        => await db.Settlements
            .Where(s => s.GroupId == groupId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(ct);

    public async Task<Settlement> CreateAsync(Settlement settlement, CancellationToken ct = default)
    {
        db.Settlements.Add(settlement);
        await db.SaveChangesAsync(ct);
        return settlement;
    }

    public async Task MarkAsSettledAsync(Guid id, CancellationToken ct = default)
    {
        var settlement = await db.Settlements.FindAsync([id], ct);
        if (settlement is not null)
        {
            settlement.IsSettled = true;
            settlement.SettledAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }
    }
}

public class ExpenseEventRepository(SmartSplitDbContext db) : IExpenseEventRepository
{
    public async Task<IReadOnlyList<ExpenseEvent>> GetByGroupIdAsync(Guid groupId, CancellationToken ct = default)
        => await db.ExpenseEvents
            .Where(e => e.GroupId == groupId)
            .OrderByDescending(e => e.OccurredAt)
            .ToListAsync(ct);

    public async Task AddAsync(ExpenseEvent expenseEvent, CancellationToken ct = default)
    {
        db.ExpenseEvents.Add(expenseEvent);
        await db.SaveChangesAsync(ct);
    }
}
