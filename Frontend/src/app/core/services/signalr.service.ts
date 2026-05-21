import { Injectable } from '@angular/core';
import { Subject } from 'rxjs';
import * as signalR from '@microsoft/signalr';

export interface SignalRNotification {
  userId: number;
  category: string;
}

export interface DataChangedEvent {
  entity: string;
}

@Injectable({ providedIn: 'root' })
export class SignalRService {
  private hub: signalR.HubConnection | null = null;

  /** Emits whenever the server pushes a personal notificationReceived event. */
  readonly notificationReceived$ = new Subject<SignalRNotification>();

  /** Emits whenever the server broadcasts a dataChanged event to the user's role group. */
  readonly dataChanged$ = new Subject<DataChangedEvent>();

  connect(userId: number, role?: string) {
    // Already connected — nothing to do.
    if (this.hub?.state === signalR.HubConnectionState.Connected) return;

    this.hub = new signalR.HubConnectionBuilder()
      .withUrl('http://localhost:5000/hubs/skillforge')
      .withAutomaticReconnect()
      .build();

    this.hub.on('notificationReceived', (data: SignalRNotification) => {
      this.notificationReceived$.next(data);
    });

    this.hub.on('dataChanged', (data: DataChangedEvent) => {
      this.dataChanged$.next(data);
    });

    this.hub.start()
      .then(() => {
        this.hub!.invoke('JoinUserGroup', userId.toString());
        if (role) this.hub!.invoke('JoinRoleGroup', role);
      })
      .catch(err => console.error('[SignalR] connection error', err));
  }

  disconnect() {
    this.hub?.stop();
    this.hub = null;
  }
}
