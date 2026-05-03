using SmartSplit.Domain.Enums;

namespace SmartSplit.Application.DTOs;

// ═══════════════════════════════════════════
// Group DTOs
// ═══════════════════════════════════════════
public record GroupDto(
    Guid Id,
    string Name,
    string? Description,
    string CreatedBy,
    DateTime CreatedAt,
    List<GroupMemberDto> Members);

public record CreateGroupRequest(
    string Name,
    string? Description,
    string CreatedBy,
    List<CreateMemberRequest> Members);

public record CreateMemberRequest(
    string Name,
    string Email);

public record GroupMemberDto(
    Guid Id,
    string Name,
    string Email);

// ═══════════════════════════════════════════
// Expense DTOs
// ═══════════════════════════════════════════
public record ExpenseDto(
    Guid Id,
    Guid GroupId,
    string Description,
    decimal Amount,
    Currency Currency,
    SplitType SplitType,
    Guid PaidByMemberId,
    string PaidByName,
    DateTime ExpenseDate,
    List<ExpenseSplitDto> Splits);

public record CreateExpenseRequest(
    Guid GroupId,
    string Description,
    decimal Amount,
    Currency Currency,
    SplitType SplitType,
    Guid PaidByMemberId,
    List<SplitDetailRequest>? SplitDetails);

public record SplitDetailRequest(
    Guid MemberId,
    decimal? ExactAmount,
    decimal? Percentage,
    int? ShareValue);

public record ExpenseSplitDto(
    Guid MemberId,
    string MemberName,
    decimal OwedAmount);

// ═══════════════════════════════════════════
// Balance & Settlement DTOs
// ═══════════════════════════════════════════
public record MemberBalanceDto(
    Guid MemberId,
    string MemberName,
    decimal TotalPaid,
    decimal TotalOwed,
    decimal NetBalance);  // Positive = owed money, Negative = owes money

public record SettlementSuggestionDto(
    Guid FromMemberId,
    string FromMemberName,
    Guid ToMemberId,
    string ToMemberName,
    decimal Amount);

public record SettlementDto(
    Guid Id,
    Guid GroupId,
    Guid FromMemberId,
    string FromMemberName,
    Guid ToMemberId,
    string ToMemberName,
    decimal Amount,
    bool IsSettled,
    DateTime? SettledAt);

public record SettleDebtRequest(
    Guid GroupId,
    Guid FromMemberId,
    Guid ToMemberId,
    decimal Amount,
    string? Note);

// ═══════════════════════════════════════════
// Event Sourcing DTOs
// ═══════════════════════════════════════════
public record ExpenseEventDto(
    Guid Id,
    string EventType,
    string PerformedBy,
    string Description,
    DateTime OccurredAt);

// ═══════════════════════════════════════════
// Group Summary (Dashboard)
// ═══════════════════════════════════════════
public record GroupSummaryDto(
    Guid GroupId,
    string GroupName,
    decimal TotalExpenses,
    int ExpenseCount,
    int MemberCount,
    List<MemberBalanceDto> Balances,
    List<SettlementSuggestionDto> SuggestedSettlements);
