import { Injectable, NgZone } from '@angular/core';
import { Subject } from 'rxjs';
import * as signalR from '@microsoft/signalr';
import { environment } from '../../environments/environment';

export interface RealTimeEvent {
  type: 'ExpenseAdded' | 'ExpenseDeleted' | 'SettlementMade' | 'BalancesUpdated';
  data: any;
}

@Injectable({ providedIn: 'root' })
export class SignalRService {
  private hubConnection!: signalR.HubConnection;
  private eventSubject = new Subject<RealTimeEvent>();

  events$ = this.eventSubject.asObservable();

  constructor(private ngZone: NgZone) {}

  start(): void {
    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(environment.hubUrl)
      .withAutomaticReconnect()
      .build();

    this.registerHandlers();

    this.hubConnection
      .start()
      .then(() => console.log('✅ SignalR Connected'))
      .catch(err => console.error('❌ SignalR Error:', err));
  }

  joinGroup(groupId: string): void {
    if (this.hubConnection?.state === signalR.HubConnectionState.Connected) {
      this.hubConnection.invoke('JoinGroup', groupId);
    }
  }

  leaveGroup(groupId: string): void {
    if (this.hubConnection?.state === signalR.HubConnectionState.Connected) {
      this.hubConnection.invoke('LeaveGroup', groupId);
    }
  }

  stop(): void {
    this.hubConnection?.stop();
  }

  private registerHandlers(): void {
    const events: RealTimeEvent['type'][] = [
      'ExpenseAdded', 'ExpenseDeleted', 'SettlementMade', 'BalancesUpdated'
    ];

    events.forEach(eventType => {
      this.hubConnection.on(eventType, (data: any) => {
        this.ngZone.run(() => {
          this.eventSubject.next({ type: eventType, data });
        });
      });
    });
  }
}
