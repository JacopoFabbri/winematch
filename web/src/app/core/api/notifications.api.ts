import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { NotificationPage, NotificationPreferences, SaveNotificationPreferences } from './notifications.models';

const NOTIFICATIONS = '/api/v1/notifications';

/** The bell, the channels per notification type and the browsers subscribed to push. */
@Injectable({ providedIn: 'root' })
export class NotificationsApi {
  private readonly http = inject(HttpClient);

  list(page: number): Promise<NotificationPage> {
    return firstValueFrom(this.http.get<NotificationPage>(NOTIFICATIONS, { params: { page } }));
  }

  async unreadCount(): Promise<number> {
    const result = await firstValueFrom(this.http.get<{ count: number }>(`${NOTIFICATIONS}/unread-count`));
    return result.count;
  }

  /** No ids: all of them. */
  markRead(ids?: readonly string[]): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${NOTIFICATIONS}/read`, { ids: ids ?? null }));
  }

  preferences(): Promise<NotificationPreferences> {
    return firstValueFrom(this.http.get<NotificationPreferences>(`${NOTIFICATIONS}/preferences`));
  }

  savePreferences(request: SaveNotificationPreferences): Promise<NotificationPreferences> {
    return firstValueFrom(this.http.put<NotificationPreferences>(`${NOTIFICATIONS}/preferences`, request));
  }

  async pushKey(): Promise<string> {
    const result = await firstValueFrom(this.http.get<{ publicKey: string }>(`${NOTIFICATIONS}/push-key`));
    return result.publicKey;
  }

  subscribe(endpoint: string, p256dh: string, auth: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${NOTIFICATIONS}/push-subscriptions`, { endpoint, p256dh, auth }));
  }

  unsubscribe(endpoint: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${NOTIFICATIONS}/push-subscriptions/remove`, { endpoint }));
  }
}
