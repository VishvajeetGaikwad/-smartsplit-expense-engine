// ═══════════════════════════════════════════
// Domain Models — mirrors backend DTOs
// ═══════════════════════════════════════════

export interface Group {
  id: string;
  name: string;
  description?: string;
  createdBy: string;
  createdAt: string;
  members: GroupMember[];
}

export interface GroupMember {
  id: string;
  name: string;
  email: string;
}

export interface CreateGroupRequest {
  name: string;
  description?: string;
  createdBy: string;
  members: CreateMemberRequest[];
}

export interface CreateMemberRequest {
  name: string;
  email: string;
}

export interface Expense {
  id: string;
  groupId: string;
  description: string;
  amount: number;
  currency: number;
  splitType: number;
  paidByMemberId: string;
  paidByName: string;
  expenseDate: string;
  splits: ExpenseSplit[];
}

export interface ExpenseSplit {
  memberId: string;
  memberName: string;
  owedAmount: number;
}

export interface CreateExpenseRequest {
  groupId: string;
  description: string;
  amount: number;
  currency: number;
  splitType: number;
  paidByMemberId: string;
  splitDetails?: SplitDetail[];
}

export interface SplitDetail {
  memberId: string;
  exactAmount?: number;
  percentage?: number;
  shareValue?: number;
}

export interface GroupSummary {
  groupId: string;
  groupName: string;
  totalExpenses: number;
  expenseCount: number;
  memberCount: number;
  balances: MemberBalance[];
  suggestedSettlements: SettlementSuggestion[];
}

export interface MemberBalance {
  memberId: string;
  memberName: string;
  totalPaid: number;
  totalOwed: number;
  netBalance: number;
}

export interface SettlementSuggestion {
  fromMemberId: string;
  fromMemberName: string;
  toMemberId: string;
  toMemberName: string;
  amount: number;
}

export interface Settlement {
  id: string;
  groupId: string;
  fromMemberId: string;
  fromMemberName: string;
  toMemberId: string;
  toMemberName: string;
  amount: number;
  isSettled: boolean;
  settledAt: string;
}

export interface SettleDebtRequest {
  groupId: string;
  fromMemberId: string;
  toMemberId: string;
  amount: number;
  note?: string;
}

export interface ExpenseEvent {
  id: string;
  eventType: string;
  performedBy: string;
  description: string;
  occurredAt: string;
}

export enum SplitType {
  Equal = 0,
  Exact = 1,
  Percentage = 2,
  Shares = 3
}

export enum Currency {
  INR = 0,
  USD = 1,
  EUR = 2,
  GBP = 3
}

export const CURRENCY_SYMBOLS: Record<number, string> = {
  0: '₹',
  1: '$',
  2: '€',
  3: '£'
};

export const SPLIT_TYPE_LABELS: Record<number, string> = {
  0: 'Equal',
  1: 'Exact',
  2: 'Percentage',
  3: 'Shares'
};
