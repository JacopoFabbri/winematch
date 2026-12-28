import { Injectable, inject, signal } from '@angular/core';
import { debounceTime, filter } from 'rxjs';
import { ChatApi } from '../api/chat.api';
import { NotificationsApi } from '../api/notifications.api';
import { LiveEvent, LiveEvents } from './live-events';

const REFRESH_DELAY_MS = 400;
const COUNTED: ReadonlySet<LiveEvent['type']> = new Set(['ready', 'message', 'read', 'chat', 'notification']);

/** The numbers next to "Chat" and the bell, refreshed when the live stream says something changed. */
@Injectable({ providedIn: 'root' })
export class UnreadCounts {
  private readonly notificationsApi = inject(NotificationsApi);
  private readonly chatApi = inject(ChatApi);
  private readonly live = inject(LiveEvents);
  private started = false;

  readonly notifications = signal(0);
  /** Unread messages in the most recent chats (the first page of the list). */
  readonly chats = signal(0);

  start(): void {
    if (this.started) {
      return;
    }

    this.started = true;
    this.live.events.pipe(filter(isCounted), debounceTime(REFRESH_DELAY_MS)).subscribe(() => void this.refresh());
    void this.refresh();
  }

  async refresh(): Promise<void> {
    try {
      const [notifications, chats] = await Promise.all([this.notificationsApi.unreadCount(), this.chatApi.list(1)]);
      this.notifications.set(notifications);
      this.chats.set(chats.items.reduce((sum, chat) => sum + chat.unread, 0));
    } catch {
      // A badge is not worth an error message: the next event refreshes it.
    }
  }
}

function isCounted(event: LiveEvent): boolean {
  return COUNTED.has(event.type);
}
