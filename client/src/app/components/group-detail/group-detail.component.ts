import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';
import { ApiService } from '../../services/api.service';
import { SignalRService } from '../../services/signalr.service';
import {
  Group, Expense, GroupSummary, ExpenseEvent,
  CreateExpenseRequest, SettleDebtRequest,
  CURRENCY_SYMBOLS, SPLIT_TYPE_LABELS, SplitType
} from '../../models/models';

@Component({
  selector: 'app-group-detail',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule],
  template: `
    <div class="detail-page" *ngIf="group">
      <!-- Header -->
      <div class="page-header">
        <a routerLink="/" class="back-link">← Back</a>
        <div class="header-info">
          <h1>{{ group.name }}</h1>
          <p class="subtitle">{{ group.description }} · {{ group.members.length }} members</p>
        </div>
      </div>

      <!-- Tab Navigation -->
      <div class="tabs">
        <button [class.active]="activeTab === 'expenses'" (click)="activeTab = 'expenses'">
          💰 Expenses
        </button>
        <button [class.active]="activeTab === 'balances'" (click)="activeTab = 'balances'; loadSummary()">
          📊 Balances
        </button>
        <button [class.active]="activeTab === 'settlements'" (click)="activeTab = 'settlements'; loadSummary()">
          🤝 Settle Up
        </button>
        <button [class.active]="activeTab === 'activity'" (click)="activeTab = 'activity'; loadActivity()">
          📜 Activity
        </button>
      </div>

      <!-- Real-time indicator -->
      <div class="realtime-badge" *ngIf="realtimeNotification">
        <span class="pulse"></span> {{ realtimeNotification }}
      </div>

      <!-- ═══ EXPENSES TAB ═══ -->
      <div *ngIf="activeTab === 'expenses'" class="tab-content">
        <div class="section-header">
          <h2>Expenses</h2>
          <button class="btn btn-primary" (click)="showExpenseForm = !showExpenseForm">
            {{ showExpenseForm ? '✕ Cancel' : '+ Add Expense' }}
          </button>
        </div>

        <!-- Add Expense Form -->
        <div class="card form-card" *ngIf="showExpenseForm">
          <div class="form-row">
            <div class="form-group">
              <label>Description</label>
              <input type="text" [(ngModel)]="newExpense.description" placeholder="What was it for?" />
            </div>
            <div class="form-group">
              <label>Amount</label>
              <input type="number" [(ngModel)]="newExpense.amount" placeholder="0.00" min="0" />
            </div>
          </div>
          <div class="form-row">
            <div class="form-group">
              <label>Paid By</label>
              <select [(ngModel)]="newExpense.paidByMemberId">
                <option value="" disabled>Select member</option>
                <option *ngFor="let m of group.members" [value]="m.id">{{ m.name }}</option>
              </select>
            </div>
            <div class="form-group">
              <label>Split Type</label>
              <select [(ngModel)]="newExpense.splitType">
                <option [ngValue]="0">Equal</option>
                <option [ngValue]="1">Exact</option>
                <option [ngValue]="2">Percentage</option>
                <option [ngValue]="3">Shares</option>
              </select>
            </div>
          </div>

          <!-- Custom split details for non-equal splits -->
          <div *ngIf="newExpense.splitType !== 0" class="split-details">
            <h4>Split Details</h4>
            <div class="split-row" *ngFor="let m of group.members">
              <span class="member-name">{{ m.name }}</span>
              <input *ngIf="newExpense.splitType === 1" type="number" placeholder="Amount"
                     (input)="updateSplitDetail(m.id, 'exactAmount', $event)" />
              <input *ngIf="newExpense.splitType === 2" type="number" placeholder="%" max="100"
                     (input)="updateSplitDetail(m.id, 'percentage', $event)" />
              <input *ngIf="newExpense.splitType === 3" type="number" placeholder="Shares" min="0"
                     (input)="updateSplitDetail(m.id, 'shareValue', $event)" />
            </div>
          </div>

          <button class="btn btn-primary" (click)="addExpense()"
                  [disabled]="!newExpense.description || !newExpense.amount || !newExpense.paidByMemberId">
            Add Expense
          </button>
        </div>

        <!-- Expenses List -->
        <div class="expense-list">
          <div class="card expense-card" *ngFor="let exp of expenses">
            <div class="expense-header">
              <div>
                <h3>{{ exp.description }}</h3>
                <p class="paid-by">{{ exp.paidByName }} paid</p>
              </div>
              <div class="expense-amount">
                <span class="amount">{{ getCurrencySymbol(exp.currency) }}{{ exp.amount | number:'1.0-2' }}</span>
                <span class="split-badge">{{ getSplitLabel(exp.splitType) }}</span>
              </div>
            </div>
            <div class="splits-breakdown">
              <div class="split-item" *ngFor="let s of exp.splits">
                <span>{{ s.memberName }}</span>
                <span class="owed">{{ getCurrencySymbol(exp.currency) }}{{ s.owedAmount | number:'1.0-2' }}</span>
              </div>
            </div>
            <div class="expense-date">{{ exp.expenseDate | date:'mediumDate' }}</div>
          </div>
        </div>

        <div class="empty-state" *ngIf="expenses.length === 0">
          <p>No expenses yet. Add your first expense!</p>
        </div>
      </div>

      <!-- ═══ BALANCES TAB ═══ -->
      <div *ngIf="activeTab === 'balances'" class="tab-content">
        <div *ngIf="summary" class="balances-section">
          <div class="stats-grid">
            <div class="stat-card">
              <div class="stat-value">{{ getCurrencySymbol(0) }}{{ summary.totalExpenses | number:'1.0-2' }}</div>
              <div class="stat-label">Total Spent</div>
            </div>
            <div class="stat-card">
              <div class="stat-value">{{ summary.expenseCount }}</div>
              <div class="stat-label">Expenses</div>
            </div>
            <div class="stat-card">
              <div class="stat-value">{{ getCurrencySymbol(0) }}{{ (summary.totalExpenses / summary.memberCount) | number:'1.0-2' }}</div>
              <div class="stat-label">Per Person</div>
            </div>
          </div>

          <h2>Member Balances</h2>
          <div class="balance-list">
            <div class="card balance-card" *ngFor="let b of summary.balances"
                 [class.positive]="b.netBalance > 0"
                 [class.negative]="b.netBalance < 0"
                 [class.settled]="b.netBalance === 0">
              <div class="balance-info">
                <div class="avatar">{{ b.memberName[0] }}</div>
                <div>
                  <h3>{{ b.memberName }}</h3>
                  <p>Paid: {{ getCurrencySymbol(0) }}{{ b.totalPaid | number:'1.0-2' }} · Owes: {{ getCurrencySymbol(0) }}{{ b.totalOwed | number:'1.0-2' }}</p>
                </div>
              </div>
              <div class="net-balance">
                <span class="amount" [class.gets-back]="b.netBalance > 0" [class.owes]="b.netBalance < 0">
                  {{ b.netBalance > 0 ? 'gets back' : b.netBalance < 0 ? 'owes' : 'settled' }}
                  {{ getCurrencySymbol(0) }}{{ (b.netBalance > 0 ? b.netBalance : -b.netBalance) | number:'1.0-2' }}
                </span>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- ═══ SETTLEMENTS TAB ═══ -->
      <div *ngIf="activeTab === 'settlements'" class="tab-content">
        <div *ngIf="summary">
          <h2>Optimized Settlements</h2>
          <p class="algo-note">
            💡 Our debt simplification algorithm minimizes the number of transfers needed.
          </p>

          <div class="settlement-list" *ngIf="summary.suggestedSettlements.length > 0">
            <div class="card settlement-card" *ngFor="let s of summary.suggestedSettlements">
              <div class="settlement-flow">
                <div class="person">
                  <div class="avatar from">{{ s.fromMemberName[0] }}</div>
                  <span>{{ s.fromMemberName }}</span>
                </div>
                <div class="arrow">
                  <span class="amount">{{ getCurrencySymbol(0) }}{{ s.amount | number:'1.0-2' }}</span>
                  <div class="arrow-line">→</div>
                </div>
                <div class="person">
                  <div class="avatar to">{{ s.toMemberName[0] }}</div>
                  <span>{{ s.toMemberName }}</span>
                </div>
              </div>
              <button class="btn btn-primary btn-sm" (click)="settleDebt(s)">
                ✓ Mark as Settled
              </button>
            </div>
          </div>

          <div class="empty-state" *ngIf="summary.suggestedSettlements.length === 0">
            <div class="empty-icon">🎉</div>
            <h3>All settled up!</h3>
            <p>No pending settlements in this group.</p>
          </div>
        </div>
      </div>

      <!-- ═══ ACTIVITY TAB ═══ -->
      <div *ngIf="activeTab === 'activity'" class="tab-content">
        <h2>Activity Log</h2>
        <p class="algo-note">📜 Event-sourced audit trail of all financial changes</p>

        <div class="timeline" *ngIf="activities.length > 0">
          <div class="timeline-item" *ngFor="let event of activities">
            <div class="timeline-dot" [ngClass]="getEventClass(event.eventType)"></div>
            <div class="timeline-content">
              <p class="event-desc">{{ event.description }}</p>
              <div class="event-meta">
                <span class="event-type">{{ event.eventType }}</span>
                <span class="event-time">{{ event.occurredAt | date:'short' }}</span>
              </div>
            </div>
          </div>
        </div>

        <div class="empty-state" *ngIf="activities.length === 0">
          <p>No activity recorded yet.</p>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .detail-page { max-width: 900px; margin: 0 auto; padding: 2rem; }
    .page-header { margin-bottom: 1.5rem; }
    .back-link { color: #667eea; text-decoration: none; font-size: 0.9rem; }
    .back-link:hover { text-decoration: underline; }
    .header-info h1 { font-size: 1.8rem; font-weight: 700; color: #1a1a2e; margin: 0.3rem 0; }
    .subtitle { color: #888; font-size: 0.9rem; }

    .tabs { display: flex; gap: 0.5rem; margin-bottom: 1.5rem; border-bottom: 2px solid #eee; padding-bottom: 0.5rem; }
    .tabs button { padding: 0.6rem 1rem; border: none; background: none; cursor: pointer; font-size: 0.9rem;
                   border-radius: 8px 8px 0 0; color: #888; font-weight: 500; transition: all 0.2s; }
    .tabs button.active { color: #667eea; background: rgba(102,126,234,0.1); border-bottom: 2px solid #667eea; }
    .tabs button:hover { color: #667eea; }

    .realtime-badge { background: #e8f5e9; color: #2e7d32; padding: 0.5rem 1rem; border-radius: 8px;
                      margin-bottom: 1rem; display: flex; align-items: center; gap: 0.5rem; font-size: 0.85rem; }
    .pulse { width: 8px; height: 8px; border-radius: 50%; background: #4caf50; animation: pulse 1.5s infinite; }
    @keyframes pulse { 0%, 100% { opacity: 1; } 50% { opacity: 0.3; } }

    .section-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
    .section-header h2 { font-size: 1.3rem; color: #1a1a2e; }
    .form-card { padding: 1.5rem; margin-bottom: 1.5rem; }
    .form-row { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin-bottom: 1rem; }
    .form-group label { display: block; font-weight: 600; margin-bottom: 0.3rem; color: #555; font-size: 0.85rem; }
    .form-group input, .form-group select { width: 100%; padding: 0.55rem; border: 1px solid #ddd;
                                             border-radius: 8px; font-size: 0.9rem; }

    .split-details { margin-bottom: 1rem; padding: 1rem; background: #f8f9fa; border-radius: 8px; }
    .split-details h4 { margin-bottom: 0.5rem; color: #555; }
    .split-row { display: flex; align-items: center; gap: 0.5rem; margin-bottom: 0.4rem; }
    .split-row .member-name { min-width: 100px; font-weight: 500; }
    .split-row input { flex: 1; padding: 0.4rem; border: 1px solid #ddd; border-radius: 6px; }

    .expense-card { padding: 1rem 1.2rem; margin-bottom: 0.8rem; }
    .expense-header { display: flex; justify-content: space-between; align-items: flex-start; }
    .expense-header h3 { font-size: 1rem; color: #1a1a2e; margin-bottom: 0.15rem; }
    .paid-by { font-size: 0.8rem; color: #888; }
    .expense-amount { text-align: right; }
    .expense-amount .amount { font-size: 1.2rem; font-weight: 700; color: #1a1a2e; }
    .split-badge { display: block; font-size: 0.7rem; color: #667eea; background: rgba(102,126,234,0.1);
                   padding: 0.15rem 0.4rem; border-radius: 4px; margin-top: 0.2rem; }
    .splits-breakdown { display: flex; gap: 1rem; flex-wrap: wrap; margin: 0.5rem 0; padding: 0.5rem 0;
                        border-top: 1px dashed #eee; }
    .split-item { font-size: 0.8rem; color: #666; }
    .split-item .owed { font-weight: 600; margin-left: 0.3rem; }
    .expense-date { font-size: 0.75rem; color: #bbb; }

    .stats-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 1rem; margin-bottom: 2rem; }
    .stat-card { background: white; border-radius: 12px; padding: 1.2rem; text-align: center;
                 box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
    .stat-value { font-size: 1.5rem; font-weight: 700; color: #1a1a2e; }
    .stat-label { font-size: 0.8rem; color: #999; margin-top: 0.3rem; }

    .balance-card { padding: 1rem 1.2rem; margin-bottom: 0.6rem; display: flex;
                    justify-content: space-between; align-items: center; }
    .balance-card.positive { border-left: 4px solid #4caf50; }
    .balance-card.negative { border-left: 4px solid #f44336; }
    .balance-card.settled { border-left: 4px solid #9e9e9e; }
    .balance-info { display: flex; align-items: center; gap: 0.8rem; }
    .balance-info .avatar { width: 40px; height: 40px; border-radius: 50%;
                            background: linear-gradient(135deg, #667eea, #764ba2);
                            color: white; display: flex; align-items: center; justify-content: center;
                            font-weight: 600; font-size: 1rem; }
    .balance-info h3 { font-size: 1rem; color: #1a1a2e; margin-bottom: 0.1rem; }
    .balance-info p { font-size: 0.8rem; color: #999; }
    .net-balance .gets-back { color: #4caf50; font-weight: 700; }
    .net-balance .owes { color: #f44336; font-weight: 700; }

    .algo-note { color: #888; font-size: 0.85rem; margin-bottom: 1.5rem; }
    .settlement-card { padding: 1.2rem; margin-bottom: 0.8rem; display: flex;
                       justify-content: space-between; align-items: center; }
    .settlement-flow { display: flex; align-items: center; gap: 1rem; }
    .person { text-align: center; }
    .person span { display: block; font-size: 0.85rem; font-weight: 500; margin-top: 0.3rem; }
    .avatar.from { width: 44px; height: 44px; border-radius: 50%; background: #ffcdd2; color: #c62828;
                   display: flex; align-items: center; justify-content: center; font-weight: 700; margin: 0 auto; }
    .avatar.to { width: 44px; height: 44px; border-radius: 50%; background: #c8e6c9; color: #2e7d32;
                 display: flex; align-items: center; justify-content: center; font-weight: 700; margin: 0 auto; }
    .arrow { text-align: center; }
    .arrow .amount { font-size: 1.1rem; font-weight: 700; color: #1a1a2e; }
    .arrow-line { font-size: 1.5rem; color: #667eea; }

    .timeline { position: relative; padding-left: 2rem; }
    .timeline::before { content: ''; position: absolute; left: 8px; top: 0; bottom: 0;
                        width: 2px; background: #e0e0e0; }
    .timeline-item { position: relative; margin-bottom: 1.2rem; }
    .timeline-dot { position: absolute; left: -2rem; top: 0.3rem; width: 18px; height: 18px;
                    border-radius: 50%; border: 3px solid white; }
    .timeline-dot.ExpenseAdded { background: #4caf50; }
    .timeline-dot.ExpenseDeleted { background: #f44336; }
    .timeline-dot.SettlementMade { background: #2196f3; }
    .timeline-content { background: white; border-radius: 8px; padding: 0.8rem 1rem;
                        box-shadow: 0 1px 4px rgba(0,0,0,0.06); }
    .event-desc { font-size: 0.9rem; color: #333; margin-bottom: 0.3rem; }
    .event-meta { display: flex; justify-content: space-between; }
    .event-type { font-size: 0.75rem; color: #667eea; font-weight: 500; }
    .event-time { font-size: 0.75rem; color: #bbb; }

    .empty-state { text-align: center; padding: 3rem; color: #999; }
    .empty-icon { font-size: 2.5rem; margin-bottom: 0.5rem; }
    .empty-state h3 { color: #666; }
  `]
})
export class GroupDetailComponent implements OnInit, OnDestroy {
  group: Group | null = null;
  expenses: Expense[] = [];
  summary: GroupSummary | null = null;
  activities: ExpenseEvent[] = [];
  activeTab: 'expenses' | 'balances' | 'settlements' | 'activity' = 'expenses';
  showExpenseForm = false;
  realtimeNotification: string | null = null;
  private sub!: Subscription;

  newExpense: CreateExpenseRequest = {
    groupId: '',
    description: '',
    amount: 0,
    currency: 0,
    splitType: 0,
    paidByMemberId: '',
    splitDetails: []
  };

  constructor(
    private route: ActivatedRoute,
    private api: ApiService,
    private signalR: SignalRService
  ) {}

  ngOnInit(): void {
    const groupId = this.route.snapshot.paramMap.get('id')!;
    this.newExpense.groupId = groupId;
    this.loadGroup(groupId);
    this.loadExpenses(groupId);

    // SignalR: join group and listen for events
    this.signalR.joinGroup(groupId);
    this.sub = this.signalR.events$.subscribe(event => {
      this.realtimeNotification = `${event.type}: ${JSON.stringify(event.data)}`;
      setTimeout(() => this.realtimeNotification = null, 5000);
      // Reload data on any change
      this.loadExpenses(groupId);
      if (this.activeTab === 'balances' || this.activeTab === 'settlements') {
        this.loadSummary();
      }
      if (this.activeTab === 'activity') {
        this.loadActivity();
      }
    });
  }

  ngOnDestroy(): void {
    if (this.group) this.signalR.leaveGroup(this.group.id);
    this.sub?.unsubscribe();
  }

  loadGroup(id: string): void {
    this.api.getGroup(id).subscribe(g => this.group = g);
  }

  loadExpenses(groupId: string): void {
    this.api.getExpenses(groupId).subscribe(e => this.expenses = e);
  }

  loadSummary(): void {
    if (!this.group) return;
    this.api.getGroupSummary(this.group.id).subscribe(s => this.summary = s);
  }

  loadActivity(): void {
    if (!this.group) return;
    this.api.getActivity(this.group.id).subscribe(a => this.activities = a);
  }

  addExpense(): void {
    // Build splitDetails for non-equal types
    const request = { ...this.newExpense };
    if (request.splitType === SplitType.Equal) {
      delete request.splitDetails;
    }
    this.api.createExpense(request).subscribe({
      next: () => {
        this.showExpenseForm = false;
        this.newExpense = { ...this.newExpense, description: '', amount: 0, paidByMemberId: '', splitDetails: [] };
        this.loadExpenses(this.group!.id);
      },
      error: (err) => console.error(err)
    });
  }

  updateSplitDetail(memberId: string, field: string, event: Event): void {
    const value = +(event.target as HTMLInputElement).value;
    if (!this.newExpense.splitDetails) this.newExpense.splitDetails = [];
    let detail = this.newExpense.splitDetails.find(d => d.memberId === memberId);
    if (!detail) {
      detail = { memberId };
      this.newExpense.splitDetails.push(detail);
    }
    if (field === 'exactAmount') detail.exactAmount = value;
    if (field === 'percentage') detail.percentage = value;
    if (field === 'shareValue') detail.shareValue = value;
  }

  settleDebt(suggestion: any): void {
    const request: SettleDebtRequest = {
      groupId: this.group!.id,
      fromMemberId: suggestion.fromMemberId,
      toMemberId: suggestion.toMemberId,
      amount: suggestion.amount,
      note: 'Settled via SmartSplit'
    };
    this.api.settleDebt(request).subscribe({
      next: () => this.loadSummary(),
      error: (err) => console.error(err)
    });
  }

  getCurrencySymbol(currency: number): string {
    return CURRENCY_SYMBOLS[currency] || '₹';
  }

  getSplitLabel(splitType: number): string {
    return SPLIT_TYPE_LABELS[splitType] || 'Unknown';
  }

  getEventClass(eventType: string): string {
    return eventType;
  }
}
