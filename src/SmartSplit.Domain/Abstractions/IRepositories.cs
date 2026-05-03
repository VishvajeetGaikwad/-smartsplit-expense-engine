using SmartSplit.Domain.Entities;

namespace SmartSplit.Domain.Abstractions;

public interface IGroupRepository
{
    Task<Group?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Group?> GetByIdWithMembersAsync(Guid id, CancellationToken ct = default);
    Task<Group?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Group>> GetAllAsync(CancellationToken ct = default);
    Task<Group> CreateAsync(Group group, CancellationToken ct = default);
    Task UpdateAsync(Group group, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface IExpenseRepository
{
    Task<Expense?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Expense>> GetByGroupIdAsync(Guid groupId, CancellationToken ct = default);
    Task<Expense> CreateAsync(Expense expense, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface ISettlementRepository
{
    Task<IReadOnlyList<Settlement>> GetByGroupIdAsync(Guid groupId, CancellationToken ct = default);
    Task<Settlement> CreateAsync(Settlement settlement, CancellationToken ct = default);
    Task MarkAsSettledAsync(Guid id, CancellationToken ct = default);
}

public interface IExpenseEventRepository
{
    Task<IReadOnlyList<ExpenseEvent>> GetByGroupIdAsync(Guid groupId, CancellationToken ct = default);
    Task AddAsync(ExpenseEvent expenseEvent, CancellationToken ct = default);
}
