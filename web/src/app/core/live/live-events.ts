import { Injectable, NgZone, inject, signal } from '@angular/core';
import { Subject } from 'rxjs';

/** Mirrors `LiveEvent` of the gateway: ids only, the page asks the API for what changed. */
export interface LiveEvent {
  readonly type: 'ready' | 'ping' | 'message' | 'read' | 'typing' | 'chat' | 'notification';
  readonly chatId: string | null;
  readonly seq: number | null;
  readonly userId: string | null;
  readonly notificationId: string | null;
  readonly at: string;
}

const STREAM = '/api/v1/events';
const TYPES: readonly LiveEvent['type'][] = ['ready', 'message', 'read', 'typing', 'chat', 'notification'];

/** The Server-Sent Events stream of the gateway; EventSource reconnects by itself (and sends the session cookie). */
@Injectable({ providedIn: 'root' })
export class LiveEvents {
  private readonly zone = inject(NgZone);
  private source: EventSource | null = null;

  readonly events = new Subject<LiveEvent>();
  readonly connected = signal(false);

  connect(): void {
    if (this.source || typeof EventSource === 'undefined') {
      return;
    }

    const source = new EventSource(STREAM);
    for (const type of TYPES) {
      source.addEventListener(type, (event) => this.emit(event as MessageEvent<string>));
    }

    source.onopen = () => this.connected.set(true);
    source.onerror = () => this.connected.set(false);
    this.source = source;
  }

  disconnect(): void {
    this.source?.close();
    this.source = null;
    this.connected.set(false);
  }

  private emit(event: MessageEvent<string>): void {
    let parsed: LiveEvent;
    try {
      parsed = JSON.parse(event.data) as LiveEvent;
    } catch {
      return;
    }

    this.zone.run(() => this.events.next(parsed));
  }
}
