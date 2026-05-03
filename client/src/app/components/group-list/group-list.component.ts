import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../services/api.service';
import { Group, CreateGroupRequest } from '../../models/models';

@Component({
  selector: 'app-group-list',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule],
  template: `
    <div class="groups-page">
      <div class="page-header">
        <h1>My Groups</h1>
        <button class="btn btn-primary" (click)="showForm = !showForm">
          {{ showForm ? '✕ Cancel' : '+ New Group' }}
        </button>
      </div>

      <!-- Create Group Form -->
      <div class="create-form" *ngIf="showForm">
        <div class="card">
          <h3>Create New Group</h3>
          <div class="form-group">
            <label>Group Name</label>
            <input type="text" [(ngModel)]="newGroup.name" placeholder="e.g., Goa Trip 2024" />
          </div>
          <div class="form-group">
            <label>Description</label>
            <input type="text" [(ngModel)]="newGroup.description" placeholder="Optional description" />
          </div>
          <div class="form-group">
            <label>Your Name</label>
            <input type="text" [(ngModel)]="newGroup.createdBy" placeholder="Your name" />
          </div>

          <div class="members-section">
            <label>Members</label>
            <div class="member-row" *ngFor="let member of newGroup.members; let i = index">
              <input type="text" [(ngModel)]="member.name" placeholder="Name" />
              <input type="email" [(ngModel)]="member.email" placeholder="Email" />
              <button class="btn btn-danger btn-sm" (click)="removeMember(i)"
                      *ngIf="newGroup.members.length > 1">✕</button>
            </div>
            <button class="btn btn-secondary btn-sm" (click)="addMember()">+ Add Member</button>
          </div>

          <button class="btn btn-primary" (click)="createGroup()" [disabled]="!isFormValid()">
            Create Group
          </button>
        </div>
      </div>

      <!-- Groups List -->
      <div class="groups-grid">
        <div class="card group-card" *ngFor="let group of groups" [routerLink]="['/groups', group.id]">
          <div class="group-icon">👥</div>
          <h3>{{ group.name }}</h3>
          <p class="description">{{ group.description || 'No description' }}</p>
          <div class="group-meta">
            <span class="badge">{{ group.members.length }} members</span>
            <span class="created-by">by {{ group.createdBy }}</span>
          </div>
          <div class="members-preview">
            <span class="avatar" *ngFor="let m of group.members.slice(0, 4)"
                  [title]="m.name">{{ m.name[0] }}</span>
            <span class="avatar more" *ngIf="group.members.length > 4">
              +{{ group.members.length - 4 }}
            </span>
          </div>
        </div>
      </div>

      <div class="empty-state" *ngIf="groups.length === 0 && !loading">
        <div class="empty-icon">📋</div>
        <h3>No groups yet</h3>
        <p>Create a group to start splitting expenses</p>
      </div>
    </div>
  `,
  styles: [`
    .groups-page { max-width: 1000px; margin: 0 auto; padding: 2rem; }
    .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 2rem; }
    .page-header h1 { font-size: 1.8rem; font-weight: 700; color: #1a1a2e; }
    .create-form { margin-bottom: 2rem; }
    .create-form .card { padding: 1.5rem; }
    .create-form h3 { margin-bottom: 1rem; color: #1a1a2e; }
    .form-group { margin-bottom: 1rem; }
    .form-group label { display: block; font-weight: 600; margin-bottom: 0.3rem; color: #555; font-size: 0.9rem; }
    .form-group input { width: 100%; padding: 0.6rem; border: 1px solid #ddd; border-radius: 8px; font-size: 0.95rem; }
    .members-section { margin-bottom: 1rem; }
    .members-section > label { display: block; font-weight: 600; margin-bottom: 0.5rem; color: #555; font-size: 0.9rem; }
    .member-row { display: flex; gap: 0.5rem; margin-bottom: 0.5rem; }
    .member-row input { flex: 1; padding: 0.5rem; border: 1px solid #ddd; border-radius: 8px; }
    .groups-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: 1.5rem; }
    .group-card { cursor: pointer; transition: transform 0.2s, box-shadow 0.2s; }
    .group-card:hover { transform: translateY(-4px); box-shadow: 0 8px 25px rgba(0,0,0,0.12); }
    .group-icon { font-size: 2rem; margin-bottom: 0.5rem; }
    .group-card h3 { font-size: 1.2rem; color: #1a1a2e; margin-bottom: 0.3rem; }
    .description { color: #888; font-size: 0.85rem; margin-bottom: 0.8rem; }
    .group-meta { display: flex; justify-content: space-between; align-items: center; margin-bottom: 0.8rem; }
    .created-by { color: #999; font-size: 0.8rem; }
    .members-preview { display: flex; gap: 0.3rem; }
    .avatar { width: 32px; height: 32px; border-radius: 50%; background: linear-gradient(135deg, #667eea, #764ba2);
              color: white; display: flex; align-items: center; justify-content: center; font-size: 0.75rem; font-weight: 600; }
    .avatar.more { background: #ddd; color: #666; }
    .empty-state { text-align: center; padding: 4rem 2rem; }
    .empty-icon { font-size: 3rem; margin-bottom: 1rem; }
    .empty-state h3 { color: #666; }
    .empty-state p { color: #999; }
  `]
})
export class GroupListComponent implements OnInit {
  groups: Group[] = [];
  loading = true;
  showForm = false;
  newGroup: CreateGroupRequest = {
    name: '',
    description: '',
    createdBy: '',
    members: [{ name: '', email: '' }]
  };

  constructor(private api: ApiService) {}

  ngOnInit(): void {
    this.loadGroups();
  }

  loadGroups(): void {
    this.api.getGroups().subscribe({
      next: (groups) => { this.groups = groups; this.loading = false; },
      error: (err) => { console.error(err); this.loading = false; }
    });
  }

  addMember(): void {
    this.newGroup.members.push({ name: '', email: '' });
  }

  removeMember(index: number): void {
    this.newGroup.members.splice(index, 1);
  }

  isFormValid(): boolean {
    return !!this.newGroup.name && !!this.newGroup.createdBy
      && this.newGroup.members.length > 0
      && this.newGroup.members.every(m => !!m.name && !!m.email);
  }

  createGroup(): void {
    if (!this.isFormValid()) return;
    this.api.createGroup(this.newGroup).subscribe({
      next: () => {
        this.showForm = false;
        this.newGroup = { name: '', description: '', createdBy: '', members: [{ name: '', email: '' }] };
        this.loadGroups();
      },
      error: (err) => console.error(err)
    });
  }
}
