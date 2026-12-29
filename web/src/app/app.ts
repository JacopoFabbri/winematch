import { Component, DestroyRef, Injector, computed, effect, inject, signal, untracked, viewChild } from '@angular/core';
import { IsActiveMatchOptions, NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  UiButton,
  UiChip,
  UiDialog,
  UiIcon,
  UiNavRail,
  UiRailItem,
  UiTabBar,
  UiTabItem,
  UiThemeToggle,
} from '@jacopofabbri/ui-kit';
import { filter, map } from 'rxjs';
import { AuthService } from './core/auth/auth.service';
import { ADMIN_LINKS, MAIN_LINKS, MORE_LINKS, NavLink, TAB_LINKS } from './core/layout/nav-links';
import { storedRailCollapsed, storeRailCollapsed } from './core/layout/rail-collapsed';
import { LiveEvent, LiveEvents } from './core/live/live-events';
import { UnreadCounts } from './core/live/unread-counts';

@Component({
  selector: 'app-root',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    UiButton,
    UiChip,
    UiDialog,
    UiIcon,
    UiNavRail,
    UiRailItem,
    UiTabBar,
    UiTabItem,
    UiThemeToggle,
  ],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  private readonly injector = inject(Injector);
  private readonly live = inject(LiveEvents);
  private readonly router = inject(Router);
  private destroyed = false;
  protected readonly auth = inject(AuthService);
  protected readonly counts = inject(UnreadCounts);

  protected readonly tabLinks = TAB_LINKS;
  protected readonly exact: IsActiveMatchOptions = { paths: 'exact', queryParams: 'ignored', fragment: 'ignored', matrixParams: 'ignored' };
  protected readonly prefix: IsActiveMatchOptions = { paths: 'subset', queryParams: 'ignored', fragment: 'ignored', matrixParams: 'ignored' };

  private readonly rail = viewChild(UiNavRail);

  /** The rail is on screen; without it (phones, visitors without access) the top bar shows instead. */
  protected readonly railShown = computed(() => {
    const rail = this.rail();
    return rail !== undefined && rail.mode() !== 'hidden';
  });
  protected readonly railCompact = computed(() => this.rail()?.mode() === 'compact');
  /** Phones with access: the tab bar at the bottom. */
  protected readonly tabBarShown = computed(() => this.auth.hasAccess() && !this.railShown());

  /** The user collapsed the rail to its icons; remembered in the browser. */
  protected readonly railCollapsed = signal(storedRailCollapsed());

  /**
   * One list: the rail projects only its direct entries, and an entry nested in @if inside @for would be dropped.
   */
  protected readonly railLinks = computed(() => (this.auth.isAdmin() ? [...MAIN_LINKS, ...ADMIN_LINKS] : MAIN_LINKS));

  protected readonly moreOpen = signal(false);
  protected readonly moreLinks = computed(() => (this.auth.isAdmin() ? [...MORE_LINKS, ...ADMIN_LINKS] : MORE_LINKS));

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.router.url),
    ),
    { initialValue: this.router.url },
  );

  /** "Altro" is lit while one of its pages is open. */
  protected readonly moreActive = computed(() => {
    const url = this.url();
    return this.moreLinks().some((link) => url === link.path || url.startsWith(`${link.path}/`) || url.startsWith(`${link.path}?`));
  });

  constructor() {
    effect(() => {
      if (this.auth.hasAccess()) {
        untracked(() => void this.startLive());
      }
    });
    effect(() => storeRailCollapsed(this.railCollapsed()));
    inject(DestroyRef).onDestroy(() => {
      this.destroyed = true;
    });
  }

  protected countOf(link: NavLink): number | null {
    if (link.count === 'chats') {
      return this.counts.chats() || null;
    }
    if (link.count === 'notifications') {
      return this.counts.notifications() || null;
    }
    return null;
  }

  /** The accessible name says the unread count, which the badge only shows. */
  protected labelOf(link: NavLink): string | null {
    const count = this.countOf(link);
    if (!count) {
      return null;
    }
    return link.count === 'chats'
      ? $localize`:@@nav.chatsUnread:Chat, ${count}:count: messaggi da leggere`
      : $localize`:@@nav.notificationsUnread:Notifiche, ${count}:count: nuove`;
  }

  protected bellLabel(): string {
    const count = this.counts.notifications();
    return count ? $localize`:@@nav.notificationsUnread:Notifiche, ${count}:count: nuove` : $localize`:@@nav.notifications:Notifiche`;
  }

  protected logout(): Promise<void> {
    this.live.disconnect();
    return this.auth.logout();
  }

  /**
   * The live stream, the badges and this browser's chat keys. The browser registers as a chat device at start, so
   * it already has key packages when someone writes for the first time; new messages are pulled (and decrypted)
   * as soon as they arrive, whichever page is open.
   */
  private async startLive(): Promise<void> {
    this.live.connect();
    this.counts.start();
    // Loaded apart: the MLS library would otherwise weigh on the first page of every visit.
    const { ChatEngine } = await import('./core/chat/chat-engine');
    // The import may end after the page is gone (tests, a closed tab): its injector no longer exists.
    if (this.destroyed) {
      return;
    }
    const engine = this.injector.get(ChatEngine);
    engine.ready().catch(() => undefined);
    this.live.events.pipe(filter(isChatMessage)).subscribe((event) => {
      engine.sync(event.chatId!).catch(() => undefined);
    });
  }
}

function isChatMessage(event: LiveEvent): boolean {
  return event.type === 'message' && event.chatId !== null;
}
