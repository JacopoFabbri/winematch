import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { NotificationsApi } from '../../core/api/notifications.api';
import { AppNotification, NotificationPage } from '../../core/api/notifications.models';
import { UnreadCounts } from '../../core/live/unread-counts';
import { Notifications } from './notifications';

function item(id: string, type: AppNotification['type'], actorName: string | null, readAt: string | null = null): AppNotification {
  return { id, type, actorId: 'a', actorName, chatId: type === 'LikeReceived' ? null : 'c1', createdAt: '2026-12-01T10:00:00Z', readAt };
}

class FakeNotificationsApi {
  marked = 0;
  page: NotificationPage = {
    items: [item('1', 'ChatStarted', 'Anna'), item('2', 'LikeReceived', null, '2026-12-01T11:00:00Z'), item('3', 'ChatBecamePermanent', 'Bruno')],
    page: 1,
    pageSize: 20,
    total: 3,
    unread: 2,
  };

  list(): Promise<NotificationPage> {
    return Promise.resolve(this.page);
  }

  markRead(): Promise<void> {
    this.marked++;
    return Promise.resolve();
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

describe('Notifications', () => {
  it('writes each notification from its data and marks them read', async () => {
    const api = new FakeNotificationsApi();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: NotificationsApi, useValue: api }, { provide: UnreadCounts, useValue: { refresh: () => Promise.resolve() } }],
    });
    const fixture = TestBed.createComponent(Notifications);
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Anna ti ha scritto.');
    expect(text).toContain('A Qualcuno piace la tua scheda gusti.');
    expect(text).toContain('Bruno ha risposto: la chat ora è definitiva.');
    expect(api.marked).toBe(1);

    const links = [...(fixture.nativeElement as HTMLElement).querySelectorAll('a')].map((a) => a.getAttribute('href'));
    expect(links).toContain('/chats/c1');
    expect(links).toContain('/likes');
  });
});
