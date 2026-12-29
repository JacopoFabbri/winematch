import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { ChatApi } from '../../core/api/chat.api';
import { Chat as ChatModel, ChatDetail } from '../../core/api/chat.models';
import { AuthService } from '../../core/auth/auth.service';
import { ChatContent } from '../../core/chat/chat-content';
import { ChatEngine, ChatReadiness, ChatSafety, ChatWaitingError } from '../../core/chat/chat-engine';
import { StoredMessage } from '../../core/chat/chat-store';
import { LiveEvent, LiveEvents } from '../../core/live/live-events';
import { UnreadCounts } from '../../core/live/unread-counts';
import { Chat } from './chat';

const CHAT: ChatModel = {
  id: 'c1',
  status: 'Temporary',
  startedBy: 'me',
  participants: [
    { userId: 'me', displayName: 'Io', lastReadAt: null },
    { userId: 'anna', displayName: 'Anna', lastReadAt: '2026-12-01T10:01:00Z' },
  ],
  createdAt: '2026-12-01T09:00:00Z',
  expiresAt: '2026-12-31T09:00:00Z',
  lastMessageAt: '2026-12-01T10:02:00Z',
  epoch: 2,
  unread: 1,
};

function message(seq: number, from: string, content: ChatContent | null, sentAt: string): StoredMessage {
  return { chatId: 'c1', seq, senderUserId: from, sentAt, content };
}

class FakeEngine {
  readonly changed = new Subject<string>();
  readiness: ChatReadiness = 'ready';
  sent: ChatContent[] = [];
  code: ChatSafety | null = null;

  safety(): Promise<ChatSafety | null> {
    return Promise.resolve(this.code);
  }

  acknowledgeSafety(_chatId: string, code: string, verified: boolean): Promise<void> {
    this.code = { code, verified, changed: false };
    return Promise.resolve();
  }

  list: StoredMessage[] = [
    message(1, 'me', { t: 'text', body: 'ciao Anna' }, '2026-12-01T10:00:00Z'),
    message(2, 'me', { t: 'text', body: 'ci sei?' }, '2026-12-01T10:00:30Z'),
    message(3, 'anna', null, '2026-12-01T10:02:00Z'),
  ];

  sync(): Promise<ChatReadiness> {
    return Promise.resolve(this.readiness);
  }

  messages(): Promise<readonly StoredMessage[]> {
    return Promise.resolve(this.list);
  }

  send(_chatId: string, content: ChatContent): Promise<StoredMessage> {
    if (this.readiness === 'waiting') {
      return Promise.reject(new ChatWaitingError());
    }

    this.sent.push(content);
    return Promise.resolve(message(4, 'me', content, '2026-12-01T10:03:00Z'));
  }
}

class FakeChatApi {
  read = 0;
  chat: ChatModel = CHAT;
  typing = 0;
  typingIndicators = true;

  get(): Promise<ChatDetail> {
    return Promise.resolve({ chat: this.chat, devices: [] });
  }

  markRead(): Promise<void> {
    this.read++;
    return Promise.resolve();
  }

  sendTyping(): Promise<void> {
    this.typing++;
    return Promise.resolve();
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

async function open(engine: FakeEngine, api: FakeChatApi, live: Subject<LiveEvent>) {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      { provide: ChatEngine, useValue: engine },
      { provide: ChatApi, useValue: { get: () => api.get(), markRead: () => api.markRead(), typing: () => api.sendTyping(), preferences: () => Promise.resolve({ readReceipts: true, typingIndicators: api.typingIndicators }) } },
      { provide: AuthService, useValue: { user: signal({ userId: 'me' }) } },
      { provide: LiveEvents, useValue: { events: live } },
      { provide: UnreadCounts, useValue: { refresh: () => Promise.resolve() } },
    ],
  });
  const fixture = TestBed.createComponent(Chat);
  fixture.componentRef.setInput('chatId', 'c1');
  fixture.detectChanges();
  await settle();
  await settle();
  fixture.detectChanges();
  return fixture;
}

describe('Chat', () => {
  it('shows the messages, "Letto" under the last read one, and marks the chat read', async () => {
    const api = new FakeChatApi();
    const fixture = await open(new FakeEngine(), api, new Subject());
    const element = fixture.nativeElement as HTMLElement;

    expect(element.textContent).toContain('ciao Anna');
    expect(element.textContent).toContain('ci sei?');
    expect(element.textContent).toContain('Messaggio non leggibile su questo browser.');
    expect(element.textContent).toContain('diventa definitiva quando ti rispondono');
    const read = [...element.querySelectorAll('li')].filter((li) => li.textContent?.includes('Letto'));
    expect(read).toHaveLength(1);
    expect(read[0].textContent).toContain('ci sei?');
    expect(api.read).toBe(1);
  });

  it('sends the draft and shows who is typing', async () => {
    const engine = new FakeEngine();
    const live = new Subject<LiveEvent>();
    const fixture = await open(engine, new FakeChatApi(), live);
    const element = fixture.nativeElement as HTMLElement;

    const textarea = element.querySelector('textarea')!;
    textarea.value = '  a presto  ';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await settle();
    expect(engine.sent).toEqual([{ t: 'text', body: 'a presto' }]);

    live.next({ type: 'typing', chatId: 'c1', seq: null, userId: 'anna', notificationId: null, at: '' });
    fixture.detectChanges();
    expect(element.textContent).toContain('Anna sta scrivendo…');
  });

  it('tells the server about typing only when the user allows it', async () => {
    for (const allowed of [true, false]) {
      TestBed.resetTestingModule();
      const api = new FakeChatApi();
      api.typingIndicators = allowed;
      const fixture = await open(new FakeEngine(), api, new Subject());
      (fixture.nativeElement as HTMLElement).querySelector('textarea')!.dispatchEvent(new Event('input'));

      expect(api.typing).toBe(allowed ? 1 : 0);
    }
  });

  it('warns about a changed safety code until the user acknowledges it', async () => {
    const engine = new FakeEngine();
    engine.code = { code: '1'.repeat(60), changed: true, verified: false };
    const fixture = await open(engine, new FakeChatApi(), new Subject());
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Il codice di sicurezza di questa chat è cambiato');

    [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Ho capito')!.click();
    await settle();
    fixture.detectChanges();

    expect(engine.code).toEqual({ code: '1'.repeat(60), changed: false, verified: false });
    expect(element.textContent).not.toContain('è cambiato');
  });

  it('explains a browser that is new to the chat and lets it write', async () => {
    const engine = new FakeEngine();
    engine.readiness = 'waiting';
    const fixture = await open(engine, new FakeChatApi(), new Subject());

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Questo browser è nuovo per questa chat');
    expect((fixture.nativeElement as HTMLElement).querySelector('textarea')!.disabled).toBe(false);
  });

  it('the chat of an event: names on the messages, nothing of who is blocked, reports by person, new people synced', async () => {
    const engine = new FakeEngine();
    engine.code = { code: '1'.repeat(60), changed: true, verified: false };
    engine.list = [
      message(1, 'anna', { t: 'text', body: 'da Anna' }, '2026-12-01T10:00:00Z'),
      message(2, 'bruno', { t: 'text', body: 'da Bruno' }, '2026-12-01T10:00:30Z'),
      message(3, 'gone', { t: 'text', body: 'da chi è uscito' }, '2026-12-01T10:02:00Z'),
    ];
    const api = new FakeChatApi();
    api.chat = {
      ...CHAT,
      status: 'Permanent',
      eventId: 'e1',
      title: 'Festa del Barolo',
      participants: [...CHAT.participants, { userId: 'bruno', displayName: 'Bruno', lastReadAt: null, hidden: true }],
    };
    const live = new Subject<LiveEvent>();
    const random = vi.spyOn(Math, 'random').mockReturnValue(0);
    const synced = vi.spyOn(engine, 'sync');
    const fixture = await open(engine, api, live);
    const element = fixture.nativeElement as HTMLElement;
    const page = fixture.componentInstance as unknown as { reportSubject(): { parentId?: string } | null };

    expect(element.textContent).toContain('Festa del Barolo');
    expect(element.querySelector('a[href="/events/e1"]')).not.toBeNull();
    expect([...element.querySelectorAll('ol li')].map((li) => li.querySelector('a, small')?.textContent?.trim())).toEqual(['Anna', 'Non è più nella chat']);
    expect(element.textContent).not.toContain('da Bruno');
    expect(element.textContent).not.toContain('codice di sicurezza');
    expect(element.textContent).not.toContain('Blocca');

    const reports = [...element.querySelectorAll('button')].filter((b) => b.textContent?.trim() === 'Segnala');
    expect(reports).toHaveLength(1);
    reports[0].click();
    expect(page.reportSubject()?.parentId).toBe('anna');

    live.next({ type: 'chat', chatId: 'c1', seq: null, userId: null, notificationId: null, at: '' });
    await settle();
    await settle();
    expect(synced).toHaveBeenCalledTimes(2);
    random.mockRestore();
  });
});
