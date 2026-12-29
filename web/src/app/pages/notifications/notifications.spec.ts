import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { NotificationsApi } from '../../core/api/notifications.api';
import { AppNotification, NotificationPage } from '../../core/api/notifications.models';
import { UnreadCounts } from '../../core/live/unread-counts';
import { Notifications } from './notifications';

const CHAT_TYPES: readonly AppNotification['type'][] = ['ChatStarted', 'ChatBecamePermanent'];
const POST_TYPES: readonly AppNotification['type'][] = ['PostTagged', 'PostCommented', 'PostLiked'];

function item(id: string, type: AppNotification['type'], actorName: string | null, readAt: string | null = null): AppNotification {
  const chatId = CHAT_TYPES.includes(type) ? 'c1' : null;
  const postId = POST_TYPES.includes(type) ? 'p1' : null;
  return { id, type, actorId: 'a', actorName, chatId, postId, createdAt: '2026-12-01T10:00:00Z', readAt };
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

  it('writes the social notifications and links to the post or to the requests', async () => {
    const api = new FakeNotificationsApi();
    api.page = { items: [item('1', 'FollowRequested', 'Anna'), item('2', 'PostCommented', 'Bruno')], page: 1, pageSize: 20, total: 2, unread: 2 };
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: NotificationsApi, useValue: api }, { provide: UnreadCounts, useValue: { refresh: () => Promise.resolve() } }],
    });
    const fixture = TestBed.createComponent(Notifications);
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Anna vuole seguirti.');
    expect(element.textContent).toContain('Bruno ha commentato il tuo post.');
    const links = [...element.querySelectorAll('a')].map((a) => a.getAttribute('href'));
    expect(links).toEqual(['/notifications/settings', '/follows/requests', '/posts/p1']);
  });

  it('says what the moderators removed, without a link', async () => {
    const api = new FakeNotificationsApi();
    api.page = { ...api.page, items: [{ ...item('9', 'ContentRemoved', null), contentType: 'PostComment' }], total: 1 };
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: NotificationsApi, useValue: api }, { provide: UnreadCounts, useValue: { refresh: () => Promise.resolve() } }],
    });
    const fixture = TestBed.createComponent(Notifications);
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.textContent).toContain('I moderatori hanno rimosso un tuo commento.');
    expect(element.querySelectorAll('li a')).toHaveLength(0);
  });
});
