import { Component, Injector, effect, inject, untracked } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { UiButton, UiChip, UiIcon, UiThemeToggle } from '@jacopofabbri/ui-kit';
import { filter } from 'rxjs';
import { AuthService } from './core/auth/auth.service';
import { LANGUAGES, LanguageService } from './core/i18n/languages';
import { LiveEvent, LiveEvents } from './core/live/live-events';
import { UnreadCounts } from './core/live/unread-counts';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, UiButton, UiChip, UiIcon, UiThemeToggle],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  private readonly injector = inject(Injector);
  private readonly live = inject(LiveEvents);
  protected readonly auth = inject(AuthService);
  protected readonly language = inject(LanguageService);
  protected readonly counts = inject(UnreadCounts);
  protected readonly languages = LANGUAGES;

  constructor() {
    effect(() => {
      if (this.auth.hasAccess()) {
        untracked(() => void this.startLive());
      }
    });
  }

  protected chatsLabel(): string {
    const count = this.counts.chats();
    return count ? $localize`:@@nav.chatsUnread:Chat, ${count}:count: messaggi da leggere` : $localize`:@@nav.chats:Chat`;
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
