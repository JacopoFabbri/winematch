import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiChip, UiCollapsiblePanel, UiEmptyState, UiPage, UiPageHeader, UiSkeleton, UiSwitch } from '@jacopofabbri/ui-kit';
import { filter } from 'rxjs';
import { ChatApi } from '../../core/api/chat.api';
import { Chat, ChatDevice, ChatPreferences } from '../../core/api/chat.models';
import { AuthService } from '../../core/auth/auth.service';
import { ChatEngine } from '../../core/chat/chat-engine';
import { errorMessageOf } from '../../core/errors/error-messages';
import { LanguageService } from '../../core/i18n/languages';
import { LiveEvent, LiveEvents } from '../../core/live/live-events';

const LIST_EVENTS: ReadonlySet<LiveEvent['type']> = new Set(['message', 'read', 'chat']);

/** The user's chats, most recent first, and the browsers that can read them. */
@Component({
  selector: 'app-chats',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiButton, UiChip, UiAlert, UiEmptyState, UiSkeleton, UiSwitch, UiCollapsiblePanel],
  templateUrl: './chats.html',
  styleUrl: './chats.scss',
})
export class Chats implements OnInit {
  private readonly api = inject(ChatApi);
  private readonly engine = inject(ChatEngine);
  private readonly me = inject(AuthService).user().userId;
  private readonly dates = new Intl.DateTimeFormat(inject(LanguageService).current, { dateStyle: 'medium', timeStyle: 'short' });
  private readonly days = new Intl.DateTimeFormat(inject(LanguageService).current, { dateStyle: 'medium' });

  protected readonly items = signal<readonly Chat[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(0);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly hasMore = computed(() => this.items().length < this.total());
  protected readonly devices = signal<readonly ChatDevice[]>([]);
  protected readonly thisDevice = signal<string | null>(null);
  protected readonly devicesOpen = signal(false);
  protected readonly preferences = signal<ChatPreferences | null>(null);
  protected readonly preferencesOpen = signal(false);

  constructor() {
    inject(LiveEvents)
      .events.pipe(filter(isListEvent), takeUntilDestroyed(inject(DestroyRef)))
      .subscribe(() => void this.fetch(1));
  }

  async ngOnInit(): Promise<void> {
    await this.fetch(1);
    this.loading.set(false);
    void this.loadDevices();
    void this.loadPreferences();
  }

  protected nameOf(chat: Chat): string {
    if (chat.eventId) {
      return chat.title ?? $localize`:@@chat.eventChat:Chat dell'evento`;
    }

    const other = chat.participants.find((p) => p.userId !== this.me);
    return other?.displayName ?? $localize`:@@chat.deletedProfile:Profilo eliminato`;
  }

  protected statusOf(chat: Chat): string {
    if (chat.eventId) {
      return $localize`:@@chats.group:Chat dell'evento · persone: ${chat.participants.length}:count:`;
    }

    if (chat.status === 'Permanent' || !chat.expiresAt) {
      return '';
    }

    return $localize`:@@chats.expires:Temporanea · scade il ${this.days.format(new Date(chat.expiresAt))}:date:`;
  }

  protected lastActivityOf(chat: Chat): string {
    return this.dates.format(new Date(chat.lastMessageAt ?? chat.createdAt));
  }

  protected unreadLabel(chat: Chat): string {
    return $localize`:@@chats.unread:${chat.unread}:count: da leggere`;
  }

  protected deviceLabel(device: ChatDevice): string {
    return $localize`:@@chats.deviceSince:Aggiunto il ${this.days.format(new Date(device.createdAt))}:date: · ultimo uso il ${this.days.format(new Date(device.lastSeenAt))}:seen:`;
  }

  protected async loadMore(): Promise<void> {
    await this.fetch(this.page() + 1);
  }

  /** A browser removed here can no longer read new messages; its old messages stay only on that browser. */
  protected async removeDevice(device: ChatDevice): Promise<void> {
    this.error.set(null);
    try {
      await this.api.removeDevice(device.deviceId);
      this.devices.update((list) => list.filter((d) => d.deviceId !== device.deviceId));
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }

  /** The switch moves at once and goes back if the server refuses. */
  protected async setPreference(change: Partial<ChatPreferences>): Promise<void> {
    const before = this.preferences();
    if (!before) {
      return;
    }
    const wanted = { ...before, ...change };
    this.error.set(null);
    this.preferences.set(wanted);
    try {
      await this.api.savePreferences(wanted);
    } catch (error) {
      this.preferences.set(before);
      this.error.set(errorMessageOf(error));
    }
  }

  private async loadPreferences(): Promise<void> {
    // Without them the panel is not shown: a switch in the wrong position would be worse.
    this.preferences.set(await this.api.preferences().catch(() => null));
  }

  private async fetch(page: number): Promise<void> {
    this.error.set(null);
    try {
      const result = await this.api.list(page);
      this.items.update((list) => (page === 1 ? result.items : [...list, ...result.items]));
      this.total.set(result.total);
      this.page.set(page);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }

  private async loadDevices(): Promise<void> {
    try {
      const [devices, current] = await Promise.all([this.api.devices(), this.engine.deviceId()]);
      this.devices.set(devices);
      this.thisDevice.set(current);
    } catch {
      // The list of chats is what matters here; the devices show up on the next visit.
    }
  }
}

function isListEvent(event: LiveEvent): boolean {
  return LIST_EVENTS.has(event.type);
}
