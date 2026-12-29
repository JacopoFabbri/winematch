import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { computed, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { App } from './app';
import { AuthService } from './core/auth/auth.service';
import { LiveEvent, LiveEvents } from './core/live/live-events';
import { UnreadCounts } from './core/live/unread-counts';

class FakeAuth {
  readonly access = signal(true);
  readonly admin = signal(false);
  readonly isAuthenticated = signal(true);
  readonly hasAccess = computed(() => this.access());
  readonly isAdmin = computed(() => this.admin());
  logout(): Promise<void> {
    return Promise.resolve();
  }
}

class FakeLive {
  readonly events = new Subject<LiveEvent>();
  connect(): void {
    // No stream in a test.
  }
  disconnect(): void {
    // No stream in a test.
  }
}

class FakeCounts {
  readonly chats = signal(3);
  readonly notifications = signal(0);
  start(): void {
    // The numbers are set by the test.
  }
}

const PHONE_WIDTH = 400;
const DESKTOP_WIDTH = 1440;

function render(width: number, auth = new FakeAuth()): HTMLElement {
  return mount(width, auth).nativeElement as HTMLElement;
}

function mount(width: number, auth = new FakeAuth()): ComponentFixture<App> {
  window.innerWidth = width;
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: AuthService, useValue: auth },
      { provide: LiveEvents, useClass: FakeLive },
      { provide: UnreadCounts, useClass: FakeCounts },
    ],
  });
  const fixture = TestBed.createComponent(App);
  fixture.detectChanges();
  return fixture;
}

function texts(elements: NodeListOf<Element>): string[] {
  return [...elements].map((element) => element.textContent?.replace(/\s+/g, ' ').trim() ?? '');
}

describe('App navigation', () => {
  afterEach(() => {
    localStorage.clear();
  });

  it('puts every section in the rail on wide screens, without the tab bar', () => {
    const element = render(DESKTOP_WIDTH);
    expect(texts(element.querySelectorAll('a.ui-rail-item'))).toEqual([
      'Feed',
      'Pool',
      'Scansiona',
      'Chat 3',
      'La mia scheda',
      'Catalogo',
      'Eventi',
      'Like ricevuti',
      'Notifiche',
    ]);
    expect(element.querySelector('ui-tab-bar')).toBeNull();
    expect(element.querySelector('.topbar')).toBeNull();
  });

  it('adds the administration to the rail for admins', () => {
    const auth = new FakeAuth();
    auth.admin.set(true);
    const element = render(DESKTOP_WIDTH, auth);
    expect(texts(element.querySelectorAll('a.ui-rail-item')).slice(-2)).toEqual(['Approvazioni', 'Segnalazioni']);
  });

  it('shows the five main sections and "Altro" in the tab bar on phones, with the unread chats as a badge', () => {
    const element = render(PHONE_WIDTH);
    const items = element.querySelectorAll('ui-tab-bar .ui-tab-item');
    expect(texts(element.querySelectorAll('ui-tab-bar .ui-tab-item .label'))).toEqual(['Feed', 'Pool', 'Scansiona', 'Chat', 'Scheda', 'Altro']);
    expect(items[3].querySelector('.badge')?.textContent?.trim()).toBe('3');
    expect(items[3].getAttribute('aria-label')).toBe('Chat, 3 messaggi da leggere');
    expect(element.querySelector('ui-nav-rail a.ui-rail-item')).toBeNull();
    expect(element.querySelector('.topbar')).not.toBeNull();
  });

  it('opens the other sections from "Altro", admin pages included', async () => {
    const auth = new FakeAuth();
    auth.admin.set(true);
    const fixture = mount(PHONE_WIDTH, auth);
    const element = fixture.nativeElement as HTMLElement;
    const more = [...element.querySelectorAll<HTMLButtonElement>('ui-tab-bar button')].at(-1)!;
    expect(more.getAttribute('aria-haspopup')).toBe('dialog');
    expect(element.querySelector('nav.more')).toBeNull();

    more.click();
    fixture.detectChanges();
    await fixture.whenStable();
    expect(texts(element.querySelectorAll('nav.more a'))).toEqual(['Catalogo', 'Eventi', 'Like ricevuti', 'Notifiche', 'Approvazioni', 'Segnalazioni']);
  });

  it('shows no navigation to a visitor without access', () => {
    const auth = new FakeAuth();
    auth.access.set(false);
    const element = render(PHONE_WIDTH, auth);
    expect(element.querySelector('ui-tab-bar')).toBeNull();
    expect(element.querySelector('ui-nav-rail')).toBeNull();
    expect(element.querySelector('.topbar')).not.toBeNull();
  });
});
