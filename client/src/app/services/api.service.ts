import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  Group, CreateGroupRequest, Expense, CreateExpenseRequest,
  GroupSummary, Settlement, SettleDebtRequest, ExpenseEvent
} from '../models/models';
import { environment } from '../../environments/environment';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private baseUrl = environment.apiUrl;

  constructor(private http: HttpClient) {}

  // ═══ Groups ═══
  getGroups(): Observable<Group[]> {
    return this.http.get<Group[]>(`${this.baseUrl}/groups`);
  }

  getGroup(id: string): Observable<Group> {
    return this.http.get<Group>(`${this.baseUrl}/groups/${id}`);
  }

  createGroup(request: CreateGroupRequest): Observable<Group> {
    return this.http.post<Group>(`${this.baseUrl}/groups`, request);
  }

  deleteGroup(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/groups/${id}`);
  }

  // ═══ Expenses ═══
  getExpenses(groupId: string): Observable<Expense[]> {
    return this.http.get<Expense[]>(`${this.baseUrl}/expenses/group/${groupId}`);
  }

  createExpense(request: CreateExpenseRequest): Observable<Expense> {
    return this.http.post<Expense>(`${this.baseUrl}/expenses`, request);
  }

  deleteExpense(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/expenses/${id}`);
  }

  // ═══ Settlements ═══
  getGroupSummary(groupId: string): Observable<GroupSummary> {
    return this.http.get<GroupSummary>(`${this.baseUrl}/settlements/summary/${groupId}`);
  }

  settleDebt(request: SettleDebtRequest): Observable<Settlement> {
    return this.http.post<Settlement>(`${this.baseUrl}/settlements/settle`, request);
  }

  getActivity(groupId: string): Observable<ExpenseEvent[]> {
    return this.http.get<ExpenseEvent[]>(`${this.baseUrl}/settlements/activity/${groupId}`);
  }
}
